using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Api.DTOs.PontoTrocaDtos;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/instituicoes")]
[Authorize]
public class InstituicoesController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public InstituicoesController(SaoriDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Criar(CriarInstituicaoRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nome) || string.IsNullOrWhiteSpace(dto.Endereco))
            return BadRequest(new { erro = "Nome e endereço são obrigatórios." });

        var instituicao = new Instituicao
        {
            Nome = dto.Nome.Trim(),
            Telefone = dto.Telefone,
            HorarioFuncionamento = dto.HorarioFuncionamento,
            Endereco = dto.Endereco.Trim(),
            Tipo = string.IsNullOrWhiteSpace(dto.Tipo) ? "Outro" : dto.Tipo.Trim()
        };

        _db.Instituicoes.Add(instituicao);
        await _db.SaveChangesAsync();

        return StatusCode(201, MapToDto(instituicao));
    }

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var lista = await _db.Instituicoes.OrderBy(i => i.Nome).ToListAsync();
        return Ok(lista.Select(MapToDto));
    }

    private static InstituicaoDto MapToDto(Instituicao i) => new()
    {
        IdInstituicao = i.IdInstituicao,
        Nome = i.Nome,
        Telefone = i.Telefone,
        HorarioFuncionamento = i.HorarioFuncionamento,
        Endereco = i.Endereco,
        Tipo = i.Tipo
    };
}