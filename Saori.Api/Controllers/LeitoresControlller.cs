using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Saori.Api.DTOs;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/leitores")]
[Authorize]
public class LeitoresController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public LeitoresController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("perfil")]
    public async Task<IActionResult> ObterPerfil()
    {
        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        return Ok(new LeitorDto
        {
            IdLeitor = leitor.IdLeitor,
            Nome = leitor.Nome,
            Email = leitor.Email,
            Pontos = leitor.Pontos
        });
    }

    [HttpPut("perfil")]
    public async Task<IActionResult> AtualizarPerfil(AtualizarPerfilRequestDto dto)
    {
        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        if (string.IsNullOrWhiteSpace(dto.Nome) || dto.Nome.Length < 3)
            return BadRequest(new { erro = "Nome deve ter no mínimo 3 caracteres." });

        leitor.Nome = dto.Nome.Trim();
        await _db.SaveChangesAsync();
        return NoContent();
    }
}