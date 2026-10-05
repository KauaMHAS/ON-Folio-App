using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Api.DTOs.PontoTrocaDtos;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/pontos-troca")]
[Authorize]
public class PontosTrocaController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public PontosTrocaController(SaoriDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Criar(CriarPontoTrocaRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nome) || string.IsNullOrWhiteSpace(dto.Endereco))
            return BadRequest(new { erro = "Nome e endereço são obrigatórios." });

        var instituicaoExiste = await _db.Instituicoes.AnyAsync(i => i.IdInstituicao == dto.InstituicaoId);
        if (!instituicaoExiste)
            return BadRequest(new { erro = "Instituição informada não existe." });

        var ponto = new PontoTroca
        {
            Nome = dto.Nome.Trim(),
            Endereco = dto.Endereco.Trim(),
            Tipo = string.IsNullOrWhiteSpace(dto.Tipo) ? "Outro" : dto.Tipo.Trim(),
            Latitude = dto.Latitude.HasValue ? (decimal)dto.Latitude.Value : null,   // ← conversão
            Longitude = dto.Longitude.HasValue ? (decimal)dto.Longitude.Value : null, // ← conversão
            HorarioFuncionamento = dto.HorarioFuncionamento,
            InstituicaoId = dto.InstituicaoId,
         
        };

        _db.PontosTroca.Add(ponto);
        await _db.SaveChangesAsync();

        var comInstituicao = await _db.PontosTroca
            .Include(p => p.Instituicao)
            .FirstAsync(p => p.IdTroca == ponto.IdTroca);

        return StatusCode(201, MapToDto(comInstituicao));
    }

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var pontos = await _db.PontosTroca
            .Include(p => p.Instituicao)
            .OrderBy(p => p.Nome)
            .ToListAsync();

        return Ok(pontos.Select(MapToDto));
    }

    
    [HttpGet("{id}/livros")]
    public async Task<IActionResult> LivrosArmazenados(int id)
    {
        var livros = await _db.Livros
            .Include(l => l.Fotos)
            .Where(l => l.PontoTrocaId == id)
            .ToListAsync();

        var dtos = livros.Select(l => new LivroResumoDto
        {
            IdLivro = l.IdLivro,
            Titulo = l.Titulo,
            Autor = l.Autor,
            FotoUrl = l.Fotos.OrderBy(f => f.Ordem).Select(f => f.Url).FirstOrDefault() is string url
                ? $"{Request.Scheme}://{Request.Host}{url}"
                : null
        });

        return Ok(dtos);
    }

    private static PontoTrocaDto MapToDto(PontoTroca p) => new()
    {
        IdPontoTroca = p.IdTroca,
        Nome = p.Nome,
        Endereco = p.Endereco,
        Tipo = p.Tipo,
        Latitude = p.Latitude.HasValue ? (double)p.Latitude.Value : null,   // ← conversão
        Longitude = p.Longitude.HasValue ? (double)p.Longitude.Value : null, // ← conversão
        HorarioFuncionamento = p.HorarioFuncionamento,
        InstituicaoNome = p.Instituicao.Nome,
        Descricao = p.Descricao,
    };
}