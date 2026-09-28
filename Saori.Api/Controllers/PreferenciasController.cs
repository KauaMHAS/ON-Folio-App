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
        => await SubstituirLista(dto.Itens, g => new PreferenciaGenero { Genero = g, LeitorId = LeitorIdAtual },
            _db.PreferenciaGeneros, p => p.LeitorId);

    [HttpPut("autores")]
    public async Task<IActionResult> AtualizarAutores(AtualizarListaRequestDto dto)
        => await SubstituirLista(dto.Itens, a => new PreferenciaAutor { Autor = a, LeitorId = LeitorIdAtual },
            _db.PreferenciaAutores, p => p.LeitorId);

    [HttpPut("idiomas")]
    public async Task<IActionResult> AtualizarIdiomas(AtualizarListaRequestDto dto)
        => await SubstituirLista(dto.Itens, i => new PreferenciaIdioma { Idioma = i, LeitorId = LeitorIdAtual },
            _db.PreferenciaIdiomas, p => p.LeitorId);

    private async Task<IActionResult> SubstituirLista<T>(
        List<string> itens, Func<string, T> criar, DbSet<T> conjunto, Func<T, int> pegarLeitorId) where T : class
    {
        var meuId = LeitorIdAtual;
        var existentes = conjunto.Local.AsQueryable().Any()
            ? conjunto.Where(x => pegarLeitorId(x) == meuId)
            : conjunto.Where(x => pegarLeitorId(x) == meuId);

        var paraRemover = await conjunto.Where(x => pegarLeitorId(x) == meuId).ToListAsync();
        conjunto.RemoveRange(paraRemover);

        foreach (var item in itens.Where(i => !string.IsNullOrWhiteSpace(i)).Distinct())
            conjunto.Add(criar(item.Trim()));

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