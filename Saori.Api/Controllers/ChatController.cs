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
[Route("api/match/{idMatch}/mensagens")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly SaoriDbContext _db;

    public ChatController(SaoriDbContext db)
    {
        _db = db;
    }

    private int LeitorIdAtual =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // O servidor (Render) roda em UTC: a hora mostrada precisa ser a de Brasília
    private static readonly TimeZoneInfo Fuso = ObterFuso();

    private static TimeZoneInfo ObterFuso()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
        catch { return TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "BRT", "BRT"); }
    }

    private static string Hora(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Fuso)
            .ToString("HH:mm");

    private async Task<Match?> ObterMatchDoUsuarioAsync(int idMatch)
    {
        var meuId = LeitorIdAtual;

        var match = await _db.Matches
            .FirstOrDefaultAsync(m => m.IdMatch == idMatch);

        if (match is null ||
            (match.LeitorAId != meuId && match.LeitorBId != meuId))
        {
            return null;
        }

        return match;
    }

    [HttpGet]
    public async Task<IActionResult> Listar(int idMatch)
    {
        if (await ObterMatchDoUsuarioAsync(idMatch) is null)
            return NotFound();

        var meuId = LeitorIdAtual;

        // Quem abriu o chat já está vendo as mensagens: a notificação dessa conversa vira lida
        await _db.Notificacoes
            .Where(n => n.LeitorId == meuId
                        && n.Tipo == "mensagem"
                        && n.ReferenciaId == idMatch
                        && !n.Lida)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Lida, true));

        var mensagens = await _db.MensagensChat
            .Where(m => m.MatchId == idMatch)
            .OrderBy(m => m.IdMensagem) // o id só cresce: ordem de envio garantida
            .ToListAsync();

        return Ok(mensagens.Select(m => new MensagemChatDto
        {
            IdMensagem = m.IdMensagem,
            Texto = m.Texto,
            DataEnvio = DateTime.SpecifyKind(m.DataEnvio, DateTimeKind.Utc),
            EnviadaPorMim = m.LeitorRemetenteId == meuId,
            HoraFormatada = Hora(m.DataEnvio)
        }));
    }

    [HttpPost]
    public async Task<IActionResult> Enviar(
        int idMatch,
        EnviarMensagemRequestDto dto)
    {
        var match = await ObterMatchDoUsuarioAsync(idMatch);

        if (match is null)
            return NotFound();

        if (match.Status != "Aceito")
            return Conflict(new { erro = "Esse match foi cancelado. A conversa está encerrada." });

        if (await _db.HaBloqueioEntreAsync(match.LeitorAId, match.LeitorBId))
            return Conflict(new { erro = "Não é possível enviar mensagens para este usuário." });

        if (string.IsNullOrWhiteSpace(dto.Texto))
            return BadRequest(new { erro = "Mensagem vazia." });

        var meuId = LeitorIdAtual;

        var mensagem = new MensagemChat
        {
            Texto = dto.Texto.Trim(),
            MatchId = idMatch,
            LeitorRemetenteId = meuId,
            DataEnvio = DateTime.UtcNow
        };

        _db.MensagensChat.Add(mensagem);

        // Notifica a outra pessoa (mensagens da mesma conversa viram uma notificação só)
        var outroId = match.LeitorAId == meuId ? match.LeitorBId : match.LeitorAId;
        var remetente = await _db.Leitores.FindAsync(meuId);
        await _db.NotificarMensagemAsync(outroId, remetente?.Nome ?? "Alguém", idMatch);

        await _db.SaveChangesAsync();

        return StatusCode(201, new MensagemChatDto
        {
            IdMensagem = mensagem.IdMensagem,
            Texto = mensagem.Texto,
            DataEnvio = DateTime.SpecifyKind(mensagem.DataEnvio, DateTimeKind.Utc),
            EnviadaPorMim = true,
            HoraFormatada = Hora(mensagem.DataEnvio)
        });
    }

    [HttpGet("cabecalho")]
    public async Task<IActionResult> Cabecalho(int idMatch)
    {
        var match = await ObterMatchDoUsuarioAsync(idMatch);

        if (match is null)
            return NotFound();

        var meuId = LeitorIdAtual;

        var outroId = match.LeitorAId == meuId
            ? match.LeitorBId
            : match.LeitorAId;

        var outro = await _db.Leitores.FindAsync(outroId);

        if (outro is null)
            return NotFound();

        return Ok(new
        {
            idLeitor = outro.IdLeitor,
            nome = outro.Nome,
            fotoUrl = outro.FotoUrl is null
                ? null
                : Request.Absoluta(outro.FotoUrl),
            online = Presenca.EstaOnline(outro.UltimoAcesso),
            statusPresenca = Presenca.Texto(outro.UltimoAcesso)
        });
    }
}