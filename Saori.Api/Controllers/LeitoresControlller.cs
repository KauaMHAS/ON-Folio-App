using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Api.DTOs.PontoTrocaDtos;
using Saori.Infrastructure.Data;
using System.Security.Claims;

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
            Pontos = leitor.Pontos,
            Bio = leitor.Bio,
            FotoUrl = leitor.FotoUrl is null ? null : $"{Request.Scheme}://{Request.Host}{leitor.FotoUrl}"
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
        leitor.Bio = dto.Bio?.Trim();
        await _db.SaveChangesAsync();
        return NoContent();
    }
    [HttpGet("{id}/perfil-publico")]
    public async Task<IActionResult> PerfilPublico(int id)
    {
        var meuId = LeitorIdAtual;

        // Só dá pra ver o perfil de quem você tem match
        var temMatch = await _db.Matches.AnyAsync(m =>
            (m.LeitorAId == meuId && m.LeitorBId == id) ||
            (m.LeitorBId == meuId && m.LeitorAId == id));

        if (!temMatch && id != meuId)
            return Forbid();

        var leitor = await _db.Leitores.FindAsync(id);
        if (leitor is null) return NotFound();

        var livros = await _db.Livros
            .Include(l => l.Fotos).Include(l => l.ListaDesejos)
            .Where(l => l.ListaDesejos.LeitorId == id && l.StatusLivroId == "Disponivel")
            .Take(9)
            .ToListAsync();

        var interesses = await _db.Interesses
            .Where(i => i.LeitorId == id)
            .OrderByDescending(i => i.DataAdicionado)
            .Take(9)
            .ToListAsync();

        int? idade = leitor.DataNascimento is null
            ? null
            : (int)((DateTime.UtcNow - leitor.DataNascimento.Value).TotalDays / 365.25);

        return Ok(new PerfilPublicoDto
        {
            IdLeitor = leitor.IdLeitor,
            Nome = leitor.Nome,
            Bio = leitor.Bio,
            FotoUrl = leitor.FotoUrl is null ? null : $"{Request.Scheme}://{Request.Host}{leitor.FotoUrl}",
            Idade = idade,
            Pontos = leitor.Pontos,
            LivrosQuePossui = livros.Select(l => new LivroResumoDto
            {
                IdLivro = l.IdLivro,
                Titulo = l.Titulo,
                Autor = l.Autor,
                FotoUrl = l.Fotos.OrderBy(f => f.Ordem)
                    .Select(f => $"{Request.Scheme}://{Request.Host}{f.Url}").FirstOrDefault()
            }).ToList(),
            LivrosQueProcura = interesses.Select(i => new InteresseResumoDto
            {
                Titulo = i.Titulo,
                Autor = i.Autor
            }).ToList()
        });
    }
}