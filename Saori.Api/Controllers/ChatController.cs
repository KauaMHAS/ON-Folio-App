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

        var mensagens = await _db.MensagensChat
            .Where(m => m.MatchId == idMatch)
            .OrderBy(m => m.DataEnvio)
            .ToListAsync();

        return Ok(mensagens.Select(m => new MensagemChatDto
        {
            IdMensagem = m.IdMensagem,
            Texto = m.Texto,
            DataEnvio = m.DataEnvio,
            EnviadaPorMim = m.LeitorRemetenteId == meuId,
            HoraFormatada = m.DataEnvio.ToLocalTime().ToString("HH:mm")
        }));
    }

    [HttpPost]
    public async Task<IActionResult> Enviar(
        int idMatch,
        EnviarMensagemRequestDto dto)
    {
        if (await ObterMatchDoUsuarioAsync(idMatch) is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(dto.Texto))
            return BadRequest(new { erro = "Mensagem vazia." });

        var mensagem = new MensagemChat
        {
            Texto = dto.Texto.Trim(),
            MatchId = idMatch,
            LeitorRemetenteId = LeitorIdAtual,
            DataEnvio = DateTime.UtcNow
        };

        _db.MensagensChat.Add(mensagem);
        await _db.SaveChangesAsync();

        return StatusCode(201, new MensagemChatDto
        {
            IdMensagem = mensagem.IdMensagem,
            Texto = mensagem.Texto,
            DataEnvio = mensagem.DataEnvio,
            EnviadaPorMim = true,
            HoraFormatada = mensagem.DataEnvio
                .ToLocalTime()
                .ToString("HH:mm")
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