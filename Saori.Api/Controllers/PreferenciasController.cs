using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/preferencias")]
[Authorize]
public class PreferenciasController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public PreferenciasController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Obter()
    {
        var meuId = LeitorIdAtual;
        var leitor = await _db.Leitores.FindAsync(meuId);

        var generos = await _db.PreferenciaGeneros.Where(p => p.LeitorId == meuId).Select(p => p.Genero).ToListAsync();
        var autores = await _db.PreferenciaAutores.Where(p => p.LeitorId == meuId).Select(p => p.Autor).ToListAsync();
        var idiomas = await _db.PreferenciaIdiomas.Where(p => p.LeitorId == meuId).Select(p => p.Idioma).ToListAsync();
        var bloqueios = await _db.Bloqueios.Where(b => b.LeitorId == meuId)
            .Select(b => new BloqueioDto { IdBloqueio = b.IdBloqueio, Titulo = b.Titulo, Autor = b.Autor })
            .ToListAsync();

        return Ok(new PreferenciasDto
        {
            Generos = generos,
            Autores = autores,
            Idiomas = idiomas,
            FaixaEtariaPreferida = leitor?.FaixaEtariaPreferida,
            Bloqueios = bloqueios
        });
    }

    [HttpPut("generos")]
    public async Task<IActionResult> AtualizarGeneros(AtualizarListaRequestDto dto)
    {
        var meuId = LeitorIdAtual;

        var existentes = await _db.PreferenciaGeneros.Where(p => p.LeitorId == meuId).ToListAsync();
        _db.PreferenciaGeneros.RemoveRange(existentes);

        foreach (var item in dto.Itens.Where(i => !string.IsNullOrWhiteSpace(i)).Distinct())
            _db.PreferenciaGeneros.Add(new PreferenciaGenero { Genero = item.Trim(), LeitorId = meuId });

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("autores")]
    public async Task<IActionResult> AtualizarAutores(AtualizarListaRequestDto dto)
    {
        var meuId = LeitorIdAtual;

        var existentes = await _db.PreferenciaAutores.Where(p => p.LeitorId == meuId).ToListAsync();
        _db.PreferenciaAutores.RemoveRange(existentes);

        foreach (var item in dto.Itens.Where(i => !string.IsNullOrWhiteSpace(i)).Distinct())
            _db.PreferenciaAutores.Add(new PreferenciaAutor { Autor = item.Trim(), LeitorId = meuId });

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("idiomas")]
    public async Task<IActionResult> AtualizarIdiomas(AtualizarListaRequestDto dto)
    {
        var meuId = LeitorIdAtual;

        var existentes = await _db.PreferenciaIdiomas.Where(p => p.LeitorId == meuId).ToListAsync();
        _db.PreferenciaIdiomas.RemoveRange(existentes);

        foreach (var item in dto.Itens.Where(i => !string.IsNullOrWhiteSpace(i)).Distinct())
            _db.PreferenciaIdiomas.Add(new PreferenciaIdioma { Idioma = item.Trim(), LeitorId = meuId });

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("faixa-etaria")]
    public async Task<IActionResult> AtualizarFaixaEtaria(AtualizarFaixaEtariaRequestDto dto)
    {
        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        leitor.FaixaEtariaPreferida = dto.FaixaEtaria;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("bloqueios")]
    public async Task<IActionResult> AdicionarBloqueio(AdicionarBloqueioRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Titulo))
            return BadRequest(new { erro = "Informe ao menos o título." });

        var bloqueio = new Bloqueio { Titulo = dto.Titulo.Trim(), Autor = dto.Autor?.Trim(), LeitorId = LeitorIdAtual };
        _db.Bloqueios.Add(bloqueio);
        await _db.SaveChangesAsync();

        return StatusCode(201, new BloqueioDto { IdBloqueio = bloqueio.IdBloqueio, Titulo = bloqueio.Titulo, Autor = bloqueio.Autor });
    }

    [HttpDelete("bloqueios/{id}")]
    public async Task<IActionResult> RemoverBloqueio(int id)
    {
        var bloqueio = await _db.Bloqueios.FindAsync(id);
        if (bloqueio is null || bloqueio.LeitorId != LeitorIdAtual) return NotFound();

        _db.Bloqueios.Remove(bloqueio);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}