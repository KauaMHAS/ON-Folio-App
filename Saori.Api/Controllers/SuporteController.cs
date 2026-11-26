using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

/// <summary>Suporte técnico, lado do leitor (app): abrir chamado, ver e responder.</summary>
[ApiController]
[Route("api/suporte")]
[Authorize]
public class SuporteController : ControllerBase
{
    private static readonly string[] TiposImagem = { "image/jpeg", "image/png", "image/webp", "image/gif" };
    private const long TamanhoMaximoPrint = 5 * 1024 * 1024; // 5 MB

    private readonly SaoriDbContext _db;
    private readonly SupabaseStorageService _storage;

    public SuporteController(SaoriDbContext db, SupabaseStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);

    private static MensagemSuporteDto Mapear(MensagemSuporte m) => new()
    {
        IdMensagem = m.IdMensagem,
        Texto = m.Texto,
        DoSuporte = m.DoSuporte,
        DataEnvio = Utc(m.DataEnvio)
    };

    [HttpGet("chamados")]
    public async Task<IActionResult> MeusChamados()
    {
        var meuId = LeitorIdAtual;

        var chamados = await _db.ChamadosSuporte
            .Where(c => c.LeitorId == meuId)
            .OrderByDescending(c => c.DataAtualizacao)
            .Select(c => new ChamadoResumoDto
            {
                IdChamado = c.IdChamado,
                Categoria = c.Categoria,
                Assunto = c.Assunto,
                Status = c.Status,
                DataCriacao = c.DataCriacao,
                DataAtualizacao = c.DataAtualizacao,
                RespostaNova = !c.LidoPeloLeitor,
                UltimaMensagem = c.Mensagens.OrderByDescending(m => m.IdMensagem).Select(m => m.Texto).FirstOrDefault()
            })
            .ToListAsync();

        foreach (var c in chamados)
        {
            c.DataCriacao = Utc(c.DataCriacao);
            c.DataAtualizacao = Utc(c.DataAtualizacao);
        }

        return Ok(chamados);
    }

    [HttpGet("chamados/{id}")]
    public async Task<IActionResult> Detalhe(int id)
    {
        var meuId = LeitorIdAtual;

        var c = await _db.ChamadosSuporte
            .Include(x => x.Mensagens)
            .FirstOrDefaultAsync(x => x.IdChamado == id && x.LeitorId == meuId);
        if (c is null) return NotFound();

        // Quem abriu já está vendo a resposta: some o "resposta nova" e a notificação
        if (!c.LidoPeloLeitor)
        {
            c.LidoPeloLeitor = true;
            await _db.SaveChangesAsync();
        }
        await _db.Notificacoes
            .Where(n => n.LeitorId == meuId && n.Tipo == "suporte" && n.ReferenciaId == id && !n.Lida)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Lida, true));

        var mensagens = c.Mensagens.OrderBy(m => m.IdMensagem).ToList();

        return Ok(new ChamadoDetalheDto
        {
            IdChamado = c.IdChamado,
            Categoria = c.Categoria,
            Assunto = c.Assunto,
            Status = c.Status,
            DataCriacao = Utc(c.DataCriacao),
            DataAtualizacao = Utc(c.DataAtualizacao),
            RespostaNova = false,
            UltimaMensagem = mensagens.LastOrDefault()?.Texto,
            PrintUrl = c.PrintUrl,
            InfoDispositivo = c.InfoDispositivo,
            Mensagens = mensagens.Select(Mapear).ToList()
        });
    }

    /// <summary>Abre um chamado. Multipart por causa do print opcional.</summary>
    [HttpPost("chamados")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Abrir([FromForm] NovoChamadoForm form)
    {
        var categoria = form.Categoria?.Trim() ?? "";
        var assunto = form.Assunto?.Trim() ?? "";
        var descricao = form.Descricao?.Trim() ?? "";

        if (!Suporte.Categorias.Contains(categoria))
            return BadRequest(new { erro = "Escolha uma categoria." });
        if (assunto.Length is < 3 or > 80)
            return BadRequest(new { erro = "O assunto deve ter entre 3 e 80 caracteres." });
        if (descricao.Length < 10)
            return BadRequest(new { erro = "Descreva o problema com pelo menos 10 caracteres." });
        if (descricao.Length > Suporte.MaxTexto)
            return BadRequest(new { erro = $"A descrição deve ter no máximo {Suporte.MaxTexto} caracteres." });

        // Evita abuso: no máximo 5 chamados em aberto ao mesmo tempo
        var meuId = LeitorIdAtual;
        var emAberto = await _db.ChamadosSuporte.CountAsync(c => c.LeitorId == meuId && c.Status != Suporte.Resolvido);
        if (emAberto >= 5)
            return Conflict(new { erro = "Você já tem 5 chamados em andamento. Aguarde a resposta do suporte." });

        string? printUrl = null;
        if (form.Print is { Length: > 0 })
        {
            if (form.Print.Length > TamanhoMaximoPrint)
                return BadRequest(new { erro = "O print deve ter no máximo 5 MB." });
            if (!TiposImagem.Contains(form.Print.ContentType?.ToLowerInvariant()))
                return BadRequest(new { erro = "O print precisa ser uma imagem (JPG, PNG, WEBP ou GIF)." });

            try
            {
                printUrl = await _storage.UploadAsync(form.Print, "suporte");
            }
            catch
            {
                return StatusCode(502, new { erro = "Não foi possível enviar o print agora. Tente sem ele ou mais tarde." });
            }
        }

        var agora = DateTime.UtcNow;
        var info = form.InfoDispositivo?.Trim();

        var chamado = new ChamadoSuporte
        {
            LeitorId = meuId,
            Categoria = categoria,
            Assunto = assunto,
            Status = Suporte.Aberto,
            PrintUrl = printUrl,
            InfoDispositivo = string.IsNullOrEmpty(info) ? null : info[..Math.Min(info.Length, 200)],
            LidoPeloLeitor = true,
            DataCriacao = agora,
            DataAtualizacao = agora,
            Mensagens =
            {
                new MensagemSuporte { Texto = descricao, DoSuporte = false, AutorId = meuId, DataEnvio = agora }
            }
        };

        _db.ChamadosSuporte.Add(chamado);
        await _db.SaveChangesAsync();

        return StatusCode(201, new { idChamado = chamado.IdChamado });
    }

    /// <summary>O leitor responde no chamado (se estava resolvido, reabre).</summary>
    [HttpPost("chamados/{id}/mensagens")]
    public async Task<IActionResult> Responder(int id, NovaMensagemSuporteDto dto)
    {
        var texto = dto.Texto?.Trim() ?? "";
        if (texto.Length == 0) return BadRequest(new { erro = "Mensagem vazia." });
        if (texto.Length > Suporte.MaxTexto)
            return BadRequest(new { erro = $"A mensagem deve ter no máximo {Suporte.MaxTexto} caracteres." });

        var meuId = LeitorIdAtual;
        var chamado = await _db.ChamadosSuporte.FirstOrDefaultAsync(c => c.IdChamado == id && c.LeitorId == meuId);
        if (chamado is null) return NotFound();

        var agora = DateTime.UtcNow;
        var mensagem = new MensagemSuporte
        {
            ChamadoId = id,
            Texto = texto,
            DoSuporte = false,
            AutorId = meuId,
            DataEnvio = agora
        };
        _db.MensagensSuporte.Add(mensagem);

        chamado.Status = Suporte.Aberto; // volta para a fila do suporte
        chamado.DataAtualizacao = agora;

        await _db.SaveChangesAsync();
        return StatusCode(201, Mapear(mensagem));
    }
}
