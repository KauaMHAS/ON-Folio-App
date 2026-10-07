using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/notificacoes")]
[Authorize]
public class NotificacoesController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public NotificacoesController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static string Tempo(DateTime data)
    {
        var diff = DateTime.UtcNow - data;
        return diff.TotalMinutes switch
        {
            < 1 => "agora",
            < 60 => $"há {(int)diff.TotalMinutes} min",
            < 1440 => $"há {(int)diff.TotalHours} h",
            < 10080 => $"há {(int)diff.TotalDays} d",
            _ => data.ToLocalTime().ToString("dd/MM/yyyy")
        };
    }

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var meuId = LeitorIdAtual;

        // Limpeza: lidas há mais de 30 dias
        var limite = DateTime.UtcNow.AddDays(-30);
        await _db.Notificacoes
            .Where(n => n.LeitorId == meuId && n.Lida && n.DataEnvio < limite)
            .ExecuteDeleteAsync();

        var itens = await _db.Notificacoes
            .Where(n => n.LeitorId == meuId)
            .OrderByDescending(n => n.DataEnvio)
            .Take(50)
            .ToListAsync();

        return Ok(itens.Select(n => new NotificacaoDto
        {
            IdNotificacao = n.IdNotificacao,
            Tipo = n.Tipo,
            ReferenciaId = n.ReferenciaId,
            Mensagem = n.Mensagem,
            Lida = n.Lida,
            TempoRelativo = Tempo(n.DataEnvio)
        }));
    }

    [HttpGet("nao-lidas")]
    public async Task<IActionResult> NaoLidas()
    {
        var total = await _db.Notificacoes.CountAsync(n => n.LeitorId == LeitorIdAtual && !n.Lida);
        return Ok(new { total });
    }

    [HttpPost("{id}/lida")]
    public async Task<IActionResult> MarcarLida(int id)
    {
        await _db.Notificacoes
            .Where(n => n.IdNotificacao == id && n.LeitorId == LeitorIdAtual)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Lida, true));
        return NoContent();
    }

    [HttpPost("lidas")]
    public async Task<IActionResult> MarcarTodasLidas()
    {
        await _db.Notificacoes
            .Where(n => n.LeitorId == LeitorIdAtual && !n.Lida)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Lida, true));
        return NoContent();
    }
}