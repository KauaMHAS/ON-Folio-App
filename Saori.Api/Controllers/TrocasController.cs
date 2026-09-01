using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Api.DTOs.TrocaDtos;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;
using System.Security.Claims;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/trocas")]
[Authorize]
public class TrocasController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public TrocasController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private async Task<int> IdStatusPorDescricaoAsync(string descricao)
    {
        var status = await _db.StatusTrocas.FirstAsync(s => s.Descricao == descricao);
        return status.IdStatusTroca;
    }

    [HttpPost]
    public async Task<IActionResult> Solicitar(SolicitarTrocaRequestDto dto)
    {
        var meuId = LeitorIdAtual;

        var match = await _db.Matches
            .Include(m => m.LivroA).Include(m => m.LivroB)
            .FirstOrDefaultAsync(m => m.IdMatch == dto.IdMatch);

        if (match is null) return NotFound(new { erro = "Match não encontrado." });
        if (match.LeitorAId != meuId && match.LeitorBId != meuId)
            return Forbid();

        var jaExisteTroca = await _db.Trocas.AnyAsync(t =>
            t.Livros.Any(l => l.IdLivro == match.LivroAId) &&
            t.Livros.Any(l => l.IdLivro == match.LivroBId) &&
            t.StatusTroca.Descricao != "Cancelada");

        if (jaExisteTroca)
            return Conflict(new { erro = "Já existe uma troca em andamento para esses livros." });

        var receptorId = match.LeitorAId == meuId ? match.LeitorBId : match.LeitorAId;

        var troca = new Troca
        {
            LeitorId = meuId,
            LeitorReceptorId = receptorId,
            IdStatusTroca = await IdStatusPorDescricaoAsync("Agendada")
        };

        _db.Trocas.Add(troca);
        await _db.SaveChangesAsync();

        // Vincula os dois livros a essa troca
        match.LivroA.TrocaId = troca.IdTroca;
        match.LivroB.TrocaId = troca.IdTroca;

        _db.Notificacoes.Add(new Notificacao
        {
            Mensagem = "Você recebeu uma solicitação de troca! Acesse para aceitar ou recusar.",
            DataEnvio = DateTime.UtcNow,
            Lida = false,
            LeitorId = receptorId
        });

        await _db.SaveChangesAsync();
        return StatusCode(201, new { idTroca = troca.IdTroca });
    }

    [HttpGet("minhas")]
    public async Task<IActionResult> Minhas()
    {
        var meuId = LeitorIdAtual;

        var trocas = await _db.Trocas
            .Include(t => t.StatusTroca)
            .Include(t => t.Leitor)
            .Include(t => t.LeitorReceptor)
            .Include(t => t.PontoTroca)
            .Include(t => t.Livros).ThenInclude(l => l.ListaDesejos)
            .Where(t => t.LeitorId == meuId || t.LeitorReceptorId == meuId)
            .OrderByDescending(t => t.IdTroca)
            .ToListAsync();

        var dtos = trocas.Select(t =>
        {
            bool souReceptor = t.LeitorReceptorId == meuId;
            var meuLivro = t.Livros.FirstOrDefault(l => l.ListaDesejos.LeitorId == meuId);
            var livroDoOutro = t.Livros.FirstOrDefault(l => l.ListaDesejos.LeitorId != meuId);

            return new TrocaDto
            {
                IdTroca = t.IdTroca,
                Status = t.StatusTroca.Descricao,
                OutroLeitorNome = souReceptor ? t.Leitor.Nome : (t.LeitorReceptor?.Nome ?? "—"),
                SouOReceptor = souReceptor,
                MeuLivro = meuLivro?.Titulo ?? "—",
                LivroDoOutro = livroDoOutro?.Titulo ?? "—",
                PontoTrocaNome = t.PontoTroca?.Nome,
                DataRetirada = t.DataRetirada,
                DataEntrega = t.DataEntrega
            };
        });

        return Ok(dtos);
    }

    [HttpPut("{id}/responder")]
    public async Task<IActionResult> Responder(int id, ResponderTrocaRequestDto dto)
    {
        var meuId = LeitorIdAtual;
        var troca = await _db.Trocas
            .Include(t => t.Livros)
            .Include(t => t.StatusTroca)
            .FirstOrDefaultAsync(t => t.IdTroca == id);

        if (troca is null) return NotFound();
        if (troca.LeitorReceptorId != meuId)
            return Forbid(); // só quem recebeu o pedido pode responder

        if (troca.StatusTroca.Descricao != "Agendada")
            return BadRequest(new { erro = "Essa troca já foi respondida." });

        if (dto.Aceitar)
        {
            troca.IdStatusTroca = await IdStatusPorDescricaoAsync("EmAndamento");
        }
        else
        {
            troca.IdStatusTroca = await IdStatusPorDescricaoAsync("Cancelada");
            foreach (var livro in troca.Livros) livro.TrocaId = null; // libera os livros de novo
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id}/ponto-troca")]
    public async Task<IActionResult> EscolherPontoTroca(int id, EscolherPontoTrocaRequestDto dto)
    {
        var meuId = LeitorIdAtual;
        var troca = await _db.Trocas.FirstOrDefaultAsync(t => t.IdTroca == id);

        if (troca is null) return NotFound();
        if (troca.LeitorId != meuId && troca.LeitorReceptorId != meuId)
            return Forbid();

        var pontoExiste = await _db.PontosTroca.AnyAsync(p => p.IdTroca == dto.IdPontoTroca);
        if (!pontoExiste) return BadRequest(new { erro = "Ponto de troca inválido." });

        troca.PontoTrocaId = dto.IdPontoTroca;
        troca.DataRetirada = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id}/concluir")]
    public async Task<IActionResult> Concluir(int id)
    {
        var meuId = LeitorIdAtual;
        var troca = await _db.Trocas
            .Include(t => t.StatusTroca)
            .FirstOrDefaultAsync(t => t.IdTroca == id);

        if (troca is null) return NotFound();
        if (troca.LeitorId != meuId && troca.LeitorReceptorId != meuId)
            return Forbid();

        if (troca.StatusTroca.Descricao != "EmAndamento")
            return BadRequest(new { erro = "A troca precisa estar em andamento para ser concluída." });

        troca.IdStatusTroca = await IdStatusPorDescricaoAsync("Concluida");
        troca.DataEntrega = DateTime.UtcNow;
        troca.PontosGerados = 10;

        // Recompensa simples: 10 pontos pra cada participante
        var leitorA = await _db.Leitores.FindAsync(troca.LeitorId);
        var leitorB = troca.LeitorReceptorId.HasValue
            ? await _db.Leitores.FindAsync(troca.LeitorReceptorId.Value)
            : null;

        if (leitorA is not null) leitorA.Pontos += 10;
        if (leitorB is not null) leitorB.Pontos += 10;

        await _db.SaveChangesAsync();
        return NoContent();
    }
}