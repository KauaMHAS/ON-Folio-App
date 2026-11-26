using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

/// <summary>Suporte técnico, lado do administrador (site): ver, responder e resolver chamados.</summary>
[ApiController]
[Route("api/admin/suporte")]
[Authorize]
public class AdminSuporteController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public AdminSuporteController(SaoriDbContext db) => _db = db;

    private int? IdAtual =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private async Task<bool> EhAdminAsync() =>
        IdAtual is int id && await _db.Leitores.AnyAsync(l => l.IdLeitor == id && l.EhAdmin);

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);

    [HttpGet("resumo")]
    public async Task<IActionResult> Resumo()
    {
        if (!await EhAdminAsync()) return Forbid();

        var porStatus = await _db.ChamadosSuporte
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Total = g.Count() })
            .ToListAsync();
        int Total(string s) => porStatus.FirstOrDefault(x => x.Status == s)?.Total ?? 0;

        return Ok(new ResumoSuporteDto
        {
            Abertos = Total(Suporte.Aberto),
            Respondidos = Total(Suporte.Respondido),
            Resolvidos = Total(Suporte.Resolvido)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? status, [FromQuery] string? categoria, [FromQuery] string? busca)
    {
        if (!await EhAdminAsync()) return Forbid();

        var consulta = _db.ChamadosSuporte.AsQueryable();

        if (!string.IsNullOrWhiteSpace(status)) consulta = consulta.Where(c => c.Status == status);
        if (!string.IsNullOrWhiteSpace(categoria)) consulta = consulta.Where(c => c.Categoria == categoria);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = $"%{busca.Trim()}%";
            consulta = consulta.Where(c =>
                EF.Functions.ILike(c.Assunto, termo) ||
                EF.Functions.ILike(c.Leitor.Nome, termo) ||
                EF.Functions.ILike(c.Leitor.Email, termo));
        }

        var lista = await consulta
            // Abertos (esperando o suporte) primeiro, depois os mais recentes
            .OrderBy(c => c.Status == Suporte.Aberto ? 0 : c.Status == Suporte.Respondido ? 1 : 2)
            .ThenByDescending(c => c.DataAtualizacao)
            .Take(200)
            .Select(c => new ChamadoAdminResumoDto
            {
                IdChamado = c.IdChamado,
                Categoria = c.Categoria,
                Assunto = c.Assunto,
                Status = c.Status,
                DataCriacao = c.DataCriacao,
                DataAtualizacao = c.DataAtualizacao,
                LeitorId = c.LeitorId,
                LeitorNome = c.Leitor.Nome,
                LeitorEmail = c.Leitor.Email,
                TotalMensagens = c.Mensagens.Count,
                UltimaMensagem = c.Mensagens.OrderByDescending(m => m.IdMensagem).Select(m => m.Texto).FirstOrDefault(),
                UltimaDoSuporte = c.Mensagens.OrderByDescending(m => m.IdMensagem).Select(m => m.DoSuporte).FirstOrDefault()
            })
            .ToListAsync();

        foreach (var c in lista)
        {
            c.DataCriacao = Utc(c.DataCriacao);
            c.DataAtualizacao = Utc(c.DataAtualizacao);
            if (c.UltimaMensagem is { Length: > 140 }) c.UltimaMensagem = c.UltimaMensagem[..140] + "…";
        }

        return Ok(lista);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Detalhe(int id)
    {
        if (!await EhAdminAsync()) return Forbid();

        var c = await _db.ChamadosSuporte
            .Include(x => x.Leitor)
            .Include(x => x.Mensagens)
            .FirstOrDefaultAsync(x => x.IdChamado == id);
        if (c is null) return NotFound();

        return Ok(MapearDetalhe(c));
    }

    private ChamadoAdminDetalheDto MapearDetalhe(ChamadoSuporte c)
    {
        var mensagens = c.Mensagens.OrderBy(m => m.IdMensagem).ToList();
        return new ChamadoAdminDetalheDto
        {
            IdChamado = c.IdChamado,
            Categoria = c.Categoria,
            Assunto = c.Assunto,
            Status = c.Status,
            DataCriacao = Utc(c.DataCriacao),
            DataAtualizacao = Utc(c.DataAtualizacao),
            LeitorId = c.LeitorId,
            LeitorNome = c.Leitor.Nome,
            LeitorEmail = c.Leitor.Email,
            LeitorEstado = c.Leitor.Estado,
            LeitorFotoUrl = Request.Absoluta(c.Leitor.FotoUrl),
            TotalMensagens = mensagens.Count,
            UltimaMensagem = mensagens.LastOrDefault()?.Texto,
            UltimaDoSuporte = mensagens.LastOrDefault()?.DoSuporte ?? false,
            PrintUrl = c.PrintUrl,
            InfoDispositivo = c.InfoDispositivo,
            Mensagens = mensagens.Select(m => new MensagemSuporteDto
            {
                IdMensagem = m.IdMensagem,
                Texto = m.Texto,
                DoSuporte = m.DoSuporte,
                DataEnvio = Utc(m.DataEnvio)
            }).ToList()
        };
    }

    /// <summary>O suporte responde: o leitor recebe notificação e push.</summary>
    [HttpPost("{id}/responder")]
    public async Task<IActionResult> Responder(int id, NovaMensagemSuporteDto dto)
    {
        if (!await EhAdminAsync()) return Forbid();

        var texto = dto.Texto?.Trim() ?? "";
        if (texto.Length == 0) return BadRequest(new { erro = "Escreva a resposta." });
        if (texto.Length > Suporte.MaxTexto)
            return BadRequest(new { erro = $"A resposta deve ter no máximo {Suporte.MaxTexto} caracteres." });

        var c = await _db.ChamadosSuporte
            .Include(x => x.Leitor)
            .Include(x => x.Mensagens)
            .FirstOrDefaultAsync(x => x.IdChamado == id);
        if (c is null) return NotFound();

        var agora = DateTime.UtcNow;
        c.Mensagens.Add(new MensagemSuporte
        {
            Texto = texto,
            DoSuporte = true,
            AutorId = IdAtual,
            DataEnvio = agora
        });
        c.Status = Suporte.Respondido;
        c.LidoPeloLeitor = false;
        c.DataAtualizacao = agora;

        _db.Notificar(c.LeitorId, "suporte", c.IdChamado,
            $"O suporte respondeu seu chamado \"{c.Assunto}\". Toque para ver.");

        await _db.SaveChangesAsync();
        return Ok(MapearDetalhe(c));
    }

    /// <summary>Marca como resolvido ou reabre.</summary>
    [HttpPost("{id}/status")]
    public async Task<IActionResult> AlterarStatus(int id, AlterarStatusChamadoDto dto)
    {
        if (!await EhAdminAsync()) return Forbid();

        if (dto.Status != Suporte.Resolvido && dto.Status != Suporte.Aberto)
            return BadRequest(new { erro = "Status deve ser 'Resolvido' ou 'Aberto'." });

        var c = await _db.ChamadosSuporte
            .Include(x => x.Leitor)
            .Include(x => x.Mensagens)
            .FirstOrDefaultAsync(x => x.IdChamado == id);
        if (c is null) return NotFound();

        if (c.Status != dto.Status)
        {
            c.Status = dto.Status;
            c.DataAtualizacao = DateTime.UtcNow;

            if (dto.Status == Suporte.Resolvido)
            {
                c.LidoPeloLeitor = false;
                _db.Notificar(c.LeitorId, "suporte", c.IdChamado,
                    $"Seu chamado \"{c.Assunto}\" foi marcado como resolvido.");
            }

            await _db.SaveChangesAsync();
        }

        return Ok(MapearDetalhe(c));
    }
}
