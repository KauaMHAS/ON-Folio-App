using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

/// <summary>
/// O app registra aqui o "endereço" do celular no Firebase (token),
/// para a API saber para onde mandar as notificações push.
/// </summary>
[ApiController]
[Route("api/dispositivos")]
[Authorize]
public class DispositivosController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public DispositivosController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public class DispositivoRequestDto
    {
        public string Token { get; set; } = string.Empty;
        public string? Plataforma { get; set; }
    }

    /// <summary>Registra (ou atualiza) o celular do leitor logado.</summary>
    [HttpPost]
    public async Task<IActionResult> Registrar(DispositivoRequestDto dto)
    {
        var token = dto.Token?.Trim();
        if (string.IsNullOrWhiteSpace(token) || token.Length > 512)
            return BadRequest(new { erro = "Token inválido." });

        var meuId = LeitorIdAtual;
        var existente = await _db.DispositivosPush.FirstOrDefaultAsync(d => d.Token == token);

        if (existente is null)
        {
            _db.DispositivosPush.Add(new DispositivoPush
            {
                LeitorId = meuId,
                Token = token,
                Plataforma = string.IsNullOrWhiteSpace(dto.Plataforma) ? "android" : dto.Plataforma!,
                DataAtualizacao = DateTime.UtcNow
            });
        }
        else
        {
            // Mesmo celular, outra conta: passa a notificar só quem está logado agora
            existente.LeitorId = meuId;
            existente.DataAtualizacao = DateTime.UtcNow;
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Duas chamadas iguais ao mesmo tempo: o índice único já garantiu o registro
        }

        return NoContent();
    }

    /// <summary>Ao sair da conta, o celular para de receber as notificações dela.</summary>
    [HttpPost("remover")]
    public async Task<IActionResult> Remover(DispositivoRequestDto dto)
    {
        var meuId = LeitorIdAtual;
        await _db.DispositivosPush
            .Where(d => d.Token == dto.Token && d.LeitorId == meuId)
            .ExecuteDeleteAsync();

        return NoContent();
    }
}
