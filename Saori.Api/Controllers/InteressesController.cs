using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/interesses")]
[Authorize]
public class InteressesController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public InteressesController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    public async Task<IActionResult> Adicionar(AdicionarInteresseRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Titulo))
            return BadRequest(new { erro = "Informe ao menos o título do livro que você procura." });

        var interesse = new Interesse
        {
            Titulo = dto.Titulo.Trim(),
            Autor = dto.Autor?.Trim(),
            Genero = dto.Genero?.Trim(),
            DataAdicionado = DateTime.UtcNow,
            LeitorId = LeitorIdAtual
        };

        _db.Interesses.Add(interesse);
        await _db.SaveChangesAsync();

        return StatusCode(201, MapToDto(interesse));
    }

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var interesses = await _db.Interesses
            .Where(i => i.LeitorId == LeitorIdAtual)
            .OrderByDescending(i => i.DataAdicionado)
            .ToListAsync();

        return Ok(interesses.Select(MapToDto));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Remover(int id)
    {
        var interesse = await _db.Interesses.FindAsync(id);
        if (interesse is null || interesse.LeitorId != LeitorIdAtual) return NotFound();

        _db.Interesses.Remove(interesse);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static InteresseDto MapToDto(Interesse i) => new()
    {
        IdInteresse = i.IdInteresse,
        Titulo = i.Titulo,
        Autor = i.Autor,
        Genero = i.Genero,
        DataAdicionado = i.DataAdicionado
    };
}