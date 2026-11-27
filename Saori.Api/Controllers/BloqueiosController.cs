using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

/// <summary>Bloquear, desbloquear e denunciar outro leitor.</summary>
[ApiController]
[Route("api/bloqueios")]
[Authorize]
public class BloqueiosController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public BloqueiosController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Quem eu bloqueei (Configurações > Usuários bloqueados).</summary>
    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var meuId = LeitorIdAtual;

        var lista = await _db.BloqueiosUsuario
            .Where(b => b.BloqueadorId == meuId)
            .OrderByDescending(b => b.DataCriacao)
            .Join(_db.Leitores, b => b.BloqueadoId, l => l.IdLeitor,
                (b, l) => new { l.IdLeitor, l.Nome, l.FotoUrl, b.DataCriacao })
            .ToListAsync();

        return Ok(lista.Select(x => new UsuarioBloqueadoDto
        {
            IdLeitor = x.IdLeitor,
            Nome = x.Nome,
            FotoUrl = Request.Absoluta(x.FotoUrl),
            DataBloqueio = DateTime.SpecifyKind(x.DataCriacao, DateTimeKind.Utc)
        }));
    }

    /// <summary>Se eu bloqueei essa pessoa (para o menu mostrar Bloquear ou Desbloquear).</summary>
    [HttpGet("status/{idLeitor}")]
    public async Task<IActionResult> Status(int idLeitor)
    {
        var meuId = LeitorIdAtual;
        var bloqueado = await _db.BloqueiosUsuario.AnyAsync(b => b.BloqueadorId == meuId && b.BloqueadoId == idLeitor);
        var denunciado = await _db.DenunciasUsuario.AnyAsync(d => d.DenuncianteId == meuId && d.DenunciadoId == idLeitor);
        return Ok(new { bloqueado, denunciado });
    }

    [HttpPost]
    public async Task<IActionResult> Bloquear(BloquearRequestDto dto)
    {
        var meuId = LeitorIdAtual;
        if (dto.IdLeitor == meuId) return BadRequest(new { erro = "Você não pode bloquear a si mesmo." });
        if (!await _db.Leitores.AnyAsync(l => l.IdLeitor == dto.IdLeitor)) return NotFound();

        await BloquearInternoAsync(meuId, dto.IdLeitor);
        return NoContent();
    }

    [HttpDelete("{idLeitor}")]
    public async Task<IActionResult> Desbloquear(int idLeitor)
    {
        var meuId = LeitorIdAtual;
        await _db.BloqueiosUsuario
            .Where(b => b.BloqueadorId == meuId && b.BloqueadoId == idLeitor)
            .ExecuteDeleteAsync();
        return NoContent();
    }

    /// <summary>Denúncia vira um chamado "Denúncia" no suporte (o admin vê no site).</summary>
    [HttpPost("denunciar")]
    public async Task<IActionResult> Denunciar(DenunciarRequestDto dto)
    {
        var meuId = LeitorIdAtual;
        if (dto.IdLeitor == meuId) return BadRequest(new { erro = "Você não pode denunciar a si mesmo." });
        if (!Denuncia.Motivos.Contains(dto.Motivo))
            return BadRequest(new { erro = "Escolha um motivo." });

        var descricao = dto.Descricao?.Trim() ?? "";
        if (descricao.Length > Suporte.MaxTexto - 300)
            return BadRequest(new { erro = "A descrição está muito longa." });

        var denunciado = await _db.Leitores.FindAsync(dto.IdLeitor);
        if (denunciado is null) return NotFound();

        // Só uma denúncia por pessoa: evita encher o suporte com a mesma denúncia
        if (await _db.DenunciasUsuario.AnyAsync(d => d.DenuncianteId == meuId && d.DenunciadoId == dto.IdLeitor))
            return Conflict(new { erro = $"Você já denunciou {denunciado.Nome}. Nossa equipe está analisando." });

        var agora = DateTime.UtcNow;
        var assunto = $"Denúncia: {denunciado.Nome}";
        if (assunto.Length > 80) assunto = assunto[..80];

        var texto =
            $"Motivo: {dto.Motivo}\n" +
            $"Leitor denunciado: {denunciado.Nome} (#{denunciado.IdLeitor}, {denunciado.Email})\n" +
            (dto.IdMatch is int idMatch ? $"Conversa: match #{idMatch}\n" : "") +
            (dto.TambemBloquear ? "Quem denunciou também bloqueou esse usuário.\n" : "") +
            $"\n{(descricao.Length > 0 ? descricao : "(sem descrição)")}";

        var chamado = new ChamadoSuporte
        {
            LeitorId = meuId,
            Categoria = "Denúncia",
            Assunto = assunto,
            Status = Suporte.Aberto,
            LidoPeloLeitor = true,
            DataCriacao = agora,
            DataAtualizacao = agora,
            Mensagens = { new MensagemSuporte { Texto = texto, DoSuporte = false, AutorId = meuId, DataEnvio = agora } }
        };
        _db.ChamadosSuporte.Add(chamado);
        await _db.SaveChangesAsync();

        _db.DenunciasUsuario.Add(new DenunciaUsuario
        {
            DenuncianteId = meuId,
            DenunciadoId = dto.IdLeitor,
            ChamadoId = chamado.IdChamado,
            DataCriacao = agora
        });
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Duas denúncias ao mesmo tempo (toque duplo): fica só a primeira
            _db.ChangeTracker.Clear();
            await _db.ChamadosSuporte.Where(c => c.IdChamado == chamado.IdChamado).ExecuteDeleteAsync();
            return Conflict(new { erro = $"Você já denunciou {denunciado.Nome}. Nossa equipe está analisando." });
        }

        if (dto.TambemBloquear)
            await BloquearInternoAsync(meuId, dto.IdLeitor);

        return StatusCode(201, new { idChamado = chamado.IdChamado });
    }

    /// <summary>
    /// Cria o bloqueio e encerra um match em andamento entre os dois
    /// (mesmas regras do "Cancelar match"). A pessoa bloqueada não é avisada do bloqueio.
    /// </summary>
    private async Task BloquearInternoAsync(int meuId, int outroId)
    {
        var jaExiste = await _db.BloqueiosUsuario.AnyAsync(b => b.BloqueadorId == meuId && b.BloqueadoId == outroId);
        if (!jaExiste)
            _db.BloqueiosUsuario.Add(new BloqueioUsuario { BloqueadorId = meuId, BloqueadoId = outroId, DataCriacao = DateTime.UtcNow });

        var ativos = await _db.Matches
            .Where(m => m.Status == "Aceito" && m.DataConclusao == null &&
                        ((m.LeitorAId == meuId && m.LeitorBId == outroId) ||
                         (m.LeitorAId == outroId && m.LeitorBId == meuId)))
            .ToListAsync();

        if (ativos.Count > 0)
        {
            var idsMatches = ativos.Select(m => m.IdMatch).ToList();
            var idsLivros = ativos.SelectMany(m => new[] { m.LivroAId, m.LivroBId }).ToList();

            foreach (var m in ativos)
            {
                m.Status = "Cancelado";
                m.CanceladoPorId = meuId;
                m.ConfirmouA = false;
                m.ConfirmouB = false;
            }

            // Encontros marcados deixam de valer
            var encontros = await _db.Encontros
                .Where(e => idsMatches.Contains(e.MatchId) && (e.Status == "Proposto" || e.Status == "Aceito"))
                .ToListAsync();
            foreach (var e in encontros)
            {
                e.Status = "Cancelado";
                e.DataResposta = DateTime.UtcNow;
            }

            // Trocas do fluxo antigo que nasceram desses livros
            var livros = await _db.Livros
                .Where(l => idsLivros.Contains(l.IdLivro) && l.TrocaId != null)
                .ToListAsync();
            var idsTroca = livros.Select(l => l.TrocaId!.Value).Distinct().ToList();
            if (idsTroca.Count > 0)
            {
                var cancelada = await _db.StatusTrocas.FirstAsync(s => s.Descricao == "Cancelada");
                var trocas = await _db.Trocas.Include(t => t.StatusTroca).Include(t => t.Livros)
                    .Where(t => idsTroca.Contains(t.IdTroca)).ToListAsync();
                foreach (var t in trocas.Where(t => t.StatusTroca.Descricao != "Concluida"))
                {
                    t.IdStatusTroca = cancelada.IdStatusTroca;
                    foreach (var l in t.Livros) l.TrocaId = null;
                }
            }

            // Avisos dessas conversas perdem o sentido (para os dois)
            _db.Notificacoes.RemoveRange(await _db.Notificacoes
                .Where(n => n.ReferenciaId != null && idsMatches.Contains(n.ReferenciaId.Value) &&
                            (n.Tipo == "mensagem" || n.Tipo == "confirmacao" || n.Tipo == "encontro" || n.Tipo == "match"))
                .ToListAsync());
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Dois toques ao mesmo tempo: o índice único já garantiu o bloqueio
        }
    }
}
