using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/encontros")]
[Authorize]
public class EncontrosController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public EncontrosController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static readonly TimeZoneInfo Fuso = ObterFuso();

    private static TimeZoneInfo ObterFuso()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
        catch { return TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "BRT", "BRT"); }
    }

    private static string Quando(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Fuso)
            .ToString("dd/MM 'às' HH:mm", CultureInfo.InvariantCulture);

    private async Task<Match?> CarregarMatchDoUsuarioAsync(int matchId)
    {
        var meuId = LeitorIdAtual;
        var match = await _db.Matches
            .Include(m => m.LeitorA).Include(m => m.LeitorB)
            .FirstOrDefaultAsync(m => m.IdMatch == matchId);

        if (match is null || (match.LeitorAId != meuId && match.LeitorBId != meuId)) return null;
        return match;
    }

    private async Task<Encontro?> CarregarEncontroDoUsuarioAsync(int id)
    {
        var meuId = LeitorIdAtual;
        var encontro = await _db.Encontros
            .Include(e => e.PontoTroca)
            .Include(e => e.PropostoPor)
            .Include(e => e.Match).ThenInclude(m => m.LeitorA)
            .Include(e => e.Match).ThenInclude(m => m.LeitorB)
            .FirstOrDefaultAsync(e => e.IdEncontro == id);

        if (encontro is null ||
            (encontro.Match.LeitorAId != meuId && encontro.Match.LeitorBId != meuId)) return null;
        return encontro;
    }

    private EncontroDto Mapear(Encontro e) => new()
    {
        IdEncontro = e.IdEncontro,
        MatchId = e.MatchId,
        PontoTrocaId = e.PontoTrocaId,
        PontoNome = e.PontoTroca.Nome,
        PontoEndereco = e.PontoTroca.Endereco,
        PontoHorario = e.PontoTroca.HorarioFuncionamento,
        DataHora = DateTime.SpecifyKind(e.DataHora, DateTimeKind.Utc),
        Status = e.Status,
        PropostoPorMim = e.PropostoPorId == LeitorIdAtual,
        PropostoPorNome = e.PropostoPor.Nome
    };

    private static bool Ativo(Encontro e) => e.Status == "Proposto" || e.Status == "Aceito";

    // Pontos onde dá para marcar encontro: só parceiros ativos (as bibliotecas aprovadas)
    [HttpGet("pontos")]
    public async Task<IActionResult> PontosParceiros()
    {
        var estadoLeitor = await _db.Leitores
        .Where(l => l.IdLeitor == LeitorIdAtual).Select(l => l.Estado).FirstOrDefaultAsync();

        var consulta = _db.PontosTroca.Where(p => p.Ativo && p.Origem == "Parceira");
        if (!string.IsNullOrEmpty(estadoLeitor))
            consulta = consulta.Where(p => p.Estado == estadoLeitor);

        var pontos = await consulta.OrderBy(p => p.Nome).ToListAsync();


        return Ok(pontos.Select(p => new PontoParceiroDto
        {
            IdPonto = p.IdTroca,
            Nome = p.Nome,
            Endereco = p.Endereco,
            HorarioFuncionamento = p.HorarioFuncionamento,
            FotoUrl = p.FotoUrl is null ? null : Request.Absoluta(p.FotoUrl)
        }));


    }

    // Encontro ativo (proposto ou aceito) de um match. 204 se não houver nenhum.
    [HttpGet("match/{matchId}")]
    public async Task<IActionResult> DoMatch(int matchId)
    {
        var match = await CarregarMatchDoUsuarioAsync(matchId);
        if (match is null) return NotFound();

        var encontro = await _db.Encontros
            .Include(e => e.PontoTroca)
            .Include(e => e.PropostoPor)
            .FirstOrDefaultAsync(e => e.MatchId == matchId &&
                                      (e.Status == "Proposto" || e.Status == "Aceito"));

        return encontro is null ? NoContent() : Ok(Mapear(encontro));
    }

    [HttpPost]
    public async Task<IActionResult> Propor(ProporEncontroRequestDto dto)
    {
        var match = await CarregarMatchDoUsuarioAsync(dto.MatchId);
        if (match is null) return NotFound();

        if (match.Status != "Aceito")
            return Conflict(new { erro = "Esse match não está mais ativo." });
        if (match.DataConclusao != null)
            return Conflict(new { erro = "Essa troca já foi concluída." });

        var agora = DateTime.UtcNow;
        var quando = dto.DataHora.UtcDateTime;
        if (quando <= agora.AddMinutes(30))
            return BadRequest(new { erro = "Escolha um horário futuro, com pelo menos 30 minutos de antecedência." });
        if (quando > agora.AddDays(90))
            return BadRequest(new { erro = "Escolha uma data dentro dos próximos 90 dias." });

        var ponto = await _db.PontosTroca.FirstOrDefaultAsync(p =>
            p.IdTroca == dto.PontoTrocaId && p.Ativo && p.Origem == "Parceira");
        if (ponto is null)
            return BadRequest(new { erro = "Escolha um ponto de troca parceiro." });

        var jaTem = await _db.Encontros.AnyAsync(e =>
            e.MatchId == match.IdMatch && (e.Status == "Proposto" || e.Status == "Aceito"));
        if (jaTem)
            return Conflict(new { erro = "Já existe um encontro proposto ou combinado para essa troca. Cancele-o antes de propor outro." });

        var meuId = LeitorIdAtual;
        var souA = match.LeitorAId == meuId;
        var eu = souA ? match.LeitorA : match.LeitorB;
        var outroId = souA ? match.LeitorBId : match.LeitorAId;

        var encontro = new Encontro
        {
            MatchId = match.IdMatch,
            PontoTrocaId = ponto.IdTroca,
            DataHora = quando,
            PropostoPorId = meuId,
            Status = "Proposto",
            DataCriacao = agora
        };
        _db.Encontros.Add(encontro);

        _db.Notificar(outroId, "encontro", match.IdMatch,
            $"{eu.Nome} propôs um encontro em {ponto.Nome}, {Quando(quando)}. Toque para responder.");

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // índice único: alguém criou um encontro ativo para o mesmo match ao mesmo tempo
            return Conflict(new { erro = "Já existe um encontro proposto ou combinado para essa troca." });
        }

        encontro.PontoTroca = ponto;
        encontro.PropostoPor = eu;
        return StatusCode(201, Mapear(encontro));
    }

    [HttpPost("{id}/aceitar")]
    public Task<IActionResult> Aceitar(int id) => ResponderAsync(id, aceitar: true);

    [HttpPost("{id}/recusar")]
    public Task<IActionResult> Recusar(int id) => ResponderAsync(id, aceitar: false);

    private async Task<IActionResult> ResponderAsync(int id, bool aceitar)
    {
        var encontro = await CarregarEncontroDoUsuarioAsync(id);
        if (encontro is null) return NotFound();

        var meuId = LeitorIdAtual;
        if (encontro.PropostoPorId == meuId)
            return Conflict(new { erro = "Quem propôs não pode responder à própria proposta. Aguarde a resposta ou cancele." });
        if (encontro.Status != "Proposto")
            return Conflict(new { erro = "Essa proposta não está mais aberta." });
        if (encontro.Match.Status != "Aceito" || encontro.Match.DataConclusao != null)
            return Conflict(new { erro = "Essa troca não está mais ativa." });
        if (aceitar && encontro.DataHora <= DateTime.UtcNow)
            return Conflict(new { erro = "O horário proposto já passou. Peça uma nova proposta." });

        encontro.Status = aceitar ? "Aceito" : "Recusado";
        encontro.DataResposta = DateTime.UtcNow;

        // O aviso "responda a proposta" perde o sentido
        _db.Notificacoes.RemoveRange(await _db.Notificacoes
            .Where(n => n.Tipo == "encontro" && n.ReferenciaId == encontro.MatchId && n.LeitorId == meuId)
            .ToListAsync());

        var souA = encontro.Match.LeitorAId == meuId;
        var eu = souA ? encontro.Match.LeitorA : encontro.Match.LeitorB;

        _db.Notificar(encontro.PropostoPorId, "encontro", encontro.MatchId, aceitar
            ? $"{eu.Nome} aceitou o encontro em {encontro.PontoTroca.Nome}, {Quando(encontro.DataHora)}."
            : $"{eu.Nome} recusou o encontro em {encontro.PontoTroca.Nome}, {Quando(encontro.DataHora)}.");

        await _db.SaveChangesAsync();
        return Ok(Mapear(encontro));
    }

    [HttpPost("{id}/cancelar")]
    public async Task<IActionResult> Cancelar(int id)
    {
        var encontro = await CarregarEncontroDoUsuarioAsync(id);
        if (encontro is null) return NotFound();

        if (!Ativo(encontro))
            return Conflict(new { erro = "Esse encontro não está mais ativo." });
        if (encontro.Match.DataConclusao != null)
            return Conflict(new { erro = "Essa troca já foi concluída." });

        var meuId = LeitorIdAtual;
        var souA = encontro.Match.LeitorAId == meuId;
        var eu = souA ? encontro.Match.LeitorA : encontro.Match.LeitorB;
        var outroId = souA ? encontro.Match.LeitorBId : encontro.Match.LeitorAId;

        encontro.Status = "Cancelado";
        encontro.DataResposta = DateTime.UtcNow;

        _db.Notificacoes.RemoveRange(await _db.Notificacoes
            .Where(n => n.Tipo == "encontro" && n.ReferenciaId == encontro.MatchId && n.LeitorId == outroId)
            .ToListAsync());

        _db.Notificar(outroId, "encontro", encontro.MatchId,
            $"{eu.Nome} cancelou o encontro em {encontro.PontoTroca.Nome}, {Quando(encontro.DataHora)}.");

        await _db.SaveChangesAsync();
        return Ok(Mapear(encontro));
    }
}