using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Api.DTOs.MatchDtos;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;
using System.Security.Claims;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/match")]
[Authorize]
public class MatchController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public MatchController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static bool TituloBate(string? a, string? b) =>
        string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

    private async Task<int> IdStatusTrocaPorDescricaoAsync(string descricao)
    {
        var status = await _db.StatusTrocas.FirstAsync(s => s.Descricao == descricao);
        return status.IdStatusTroca;
    }

    [HttpPost("buscar")]
    public async Task<IActionResult> Buscar()
    {
        var meuId = LeitorIdAtual;

        var meusLivros = await _db.Livros
            .Include(l => l.ListaDesejos)
            .Where(l => l.ListaDesejos.LeitorId == meuId && l.StatusLivroId == "Disponivel")
            .ToListAsync();

        var meusInteresses = await _db.Interesses
            .Where(i => i.LeitorId == meuId)
            .ToListAsync();

        var livrosDeOutros = await _db.Livros
            .Include(l => l.ListaDesejos)
            .Where(l => l.ListaDesejos.LeitorId != meuId && l.StatusLivroId == "Disponivel")
            .ToListAsync();

        var livrosQueEuQuero = livrosDeOutros
            .Where(l => meusInteresses.Any(i => TituloBate(i.Titulo, l.Titulo)))
            .ToList();

        int novos = 0;

        foreach (var livroAlvo in livrosQueEuQuero)
        {
            var donoId = livroAlvo.ListaDesejos.LeitorId;

            var interessesDoOutro = await _db.Interesses
                .Where(i => i.LeitorId == donoId)
                .ToListAsync();

            var meuLivroQueEleQuer = meusLivros.FirstOrDefault(ml =>
                interessesDoOutro.Any(i => TituloBate(i.Titulo, ml.Titulo)));

            if (meuLivroQueEleQuer is null) continue;

            var jaExiste = await _db.Matches.AnyAsync(m =>
                (m.LivroAId == meuLivroQueEleQuer.IdLivro && m.LivroBId == livroAlvo.IdLivro) ||
                (m.LivroAId == livroAlvo.IdLivro && m.LivroBId == meuLivroQueEleQuer.IdLivro));

            if (jaExiste) continue;

            _db.Matches.Add(new Match
            {
                LeitorAId = meuId,
                LivroAId = meuLivroQueEleQuer.IdLivro,
                LeitorBId = donoId,
                LivroBId = livroAlvo.IdLivro,
                Status = "Pendente"
            });

            _db.Notificacoes.Add(new Notificacao
            {
                Mensagem = $"Encontramos um match! Alguém quer seu livro \"{meuLivroQueEleQuer.Titulo}\" e tem \"{livroAlvo.Titulo}\", que você procura.",
                DataEnvio = DateTime.UtcNow,
                Lida = false,
                LeitorId = meuId
            });
            _db.Notificacoes.Add(new Notificacao
            {
                Mensagem = $"Encontramos um match! Alguém quer seu livro \"{livroAlvo.Titulo}\" e tem \"{meuLivroQueEleQuer.Titulo}\", que você procura.",
                DataEnvio = DateTime.UtcNow,
                Lida = false,
                LeitorId = donoId
            });

            novos++;
        }

        await _db.SaveChangesAsync();
        return Ok(new { novosMatches = novos });
    }

    [HttpGet("meus")]
    public async Task<IActionResult> MeusMatches()
    {
        var meuId = LeitorIdAtual;

        var matches = await _db.Matches
            .Include(m => m.LeitorA).Include(m => m.LeitorB)
            .Include(m => m.LivroA).Include(m => m.LivroB)
            .Where(m => m.LeitorAId == meuId || m.LeitorBId == meuId)
            .OrderByDescending(m => m.DataCriacao)
            .ToListAsync();

        var dtos = matches.Select(m =>
        {
            bool souA = m.LeitorAId == meuId;
            return new MatchDto
            {
                IdMatch = m.IdMatch,
                Status = m.Status,
                DataCriacao = m.DataCriacao,
                OutroLeitorNome = souA ? m.LeitorB.Nome : m.LeitorA.Nome,
                LivroQueEuOfereco = souA ? m.LivroA.Titulo : m.LivroB.Titulo,
                LivroQueEuGanho = souA ? m.LivroB.Titulo : m.LivroA.Titulo
            };
        });

        return Ok(dtos);
    }

    [HttpPut("{id}/responder")]
    public async Task<IActionResult> Responder(int id, ResponderMatchRequestDto dto)
    {
        var statusValidos = new[] { "Aceito", "Recusado", "Cancelado" };
        if (!statusValidos.Contains(dto.Status))
            return BadRequest(new { erro = "Status deve ser 'Aceito', 'Recusado' ou 'Cancelado'." });

        var meuId = LeitorIdAtual;
        var match = await _db.Matches.FindAsync(id);

        if (match is null || (match.LeitorAId != meuId && match.LeitorBId != meuId))
            return NotFound();

        match.Status = dto.Status;

        // Se o match foi recusado ou cancelado (mesmo depois de já aceito),
        // desfaz também qualquer Troca que já tinha nascido dele
        if (dto.Status == "Recusado" || dto.Status == "Cancelado")
        {
            var livrosDoMatch = await _db.Livros
                .Where(l => (l.IdLivro == match.LivroAId || l.IdLivro == match.LivroBId) && l.TrocaId != null)
                .ToListAsync();

            var idsTroca = livrosDoMatch.Select(l => l.TrocaId!.Value).Distinct().ToList();

            if (idsTroca.Count > 0)
            {
                var trocasRelacionadas = await _db.Trocas
                    .Include(t => t.StatusTroca)
                    .Include(t => t.Livros)
                    .Where(t => idsTroca.Contains(t.IdTroca))
                    .ToListAsync();

                var idStatusCancelada = await IdStatusTrocaPorDescricaoAsync("Cancelada");

                foreach (var troca in trocasRelacionadas)
                {
                    if (troca.StatusTroca.Descricao == "Concluida") continue; // não desfaz troca já finalizada

                    troca.IdStatusTroca = idStatusCancelada;
                    foreach (var livro in troca.Livros) livro.TrocaId = null; // libera os livros de novo
                }
            }

            var outroLeitorId = match.LeitorAId == meuId ? match.LeitorBId : match.LeitorAId;
            _db.Notificacoes.Add(new Notificacao
            {
                Mensagem = "Um match que você tinha foi cancelado.",
                DataEnvio = DateTime.UtcNow,
                Lida = false,
                LeitorId = outroLeitorId
            });
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }
}