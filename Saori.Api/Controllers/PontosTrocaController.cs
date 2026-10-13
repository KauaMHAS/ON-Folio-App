using System.Security.Claims;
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

    public PontosTrocaController(SaoriDbContext db)
    {
        _db = db;
    }

    // A conta de biblioteca não tem a claim de leitor, então nunca é administradora
    private async Task<bool> EhAdminAsync()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var id)
            && await _db.Leitores.AnyAsync(l => l.IdLeitor == id && l.EhAdmin);
    }

    private int? LeitorIdAtual =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpPost]
    public async Task<IActionResult> Criar(CriarPontoTrocaRequestDto dto)
    {
        // Pontos novos entram direto no app, então só a equipe pode criar por aqui.
        // Bibliotecas se cadastram pelo site e passam pela aprovação.
        if (!await EhAdminAsync())
            return Forbid();

        if (string.IsNullOrWhiteSpace(dto.Nome) ||
            string.IsNullOrWhiteSpace(dto.Endereco))
        {
            return BadRequest(new
            {
                erro = "Nome e endereço são obrigatórios."
            });
        }

        var estado = Estados.Normalizar(dto.Estado);
        if (estado is null)
            return BadRequest(new { erro = "Informe o estado (UF) do ponto." });

        var instituicaoExiste = await _db.Instituicoes
            .AnyAsync(i => i.IdInstituicao == dto.InstituicaoId);

        if (!instituicaoExiste)
        {
            return BadRequest(new
            {
                erro = "Instituição informada não existe."
            });
        }

        var ponto = new PontoTroca
        {
            Nome = dto.Nome.Trim(),
            Endereco = dto.Endereco.Trim(),
            Tipo = string.IsNullOrWhiteSpace(dto.Tipo)
                ? "Outro"
                : dto.Tipo.Trim(),
            Latitude = dto.Latitude.HasValue
                ? (decimal)dto.Latitude.Value
                : null,
            Longitude = dto.Longitude.HasValue
                ? (decimal)dto.Longitude.Value
                : null,
            HorarioFuncionamento = dto.HorarioFuncionamento,
            Estado = estado,
            InstituicaoId = dto.InstituicaoId,
            Ativo = true,
            Origem = "Sugerida"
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
        // Só os pontos aprovados aparecem no app, e só os do estado do leitor.
        // Leitor antigo, que ainda não informou o estado, vê todos até preencher.
        var id = LeitorIdAtual;
        var estadoLeitor = id is null
            ? null
            : await _db.Leitores.Where(l => l.IdLeitor == id).Select(l => l.Estado).FirstOrDefaultAsync();

        var consulta = _db.PontosTroca
            .Include(p => p.Instituicao)
            .Where(p => p.Ativo);

        if (!string.IsNullOrEmpty(estadoLeitor))
            consulta = consulta.Where(p => p.Estado == estadoLeitor);

        var pontos = await consulta.OrderBy(p => p.Nome).ToListAsync();

        return Ok(pontos.Select(MapToDto));
    }

    [HttpGet("{id}/livros")]
    public async Task<IActionResult> LivrosArmazenados(int id)
    {
        var livros = await _db.Livros
            .Include(l => l.Fotos)
            .Where(l => l.PontoTrocaId == id)
            .ToListAsync();

        var dtos = livros.Select(l =>
        {
            var fotoUrl = l.Fotos
                .OrderBy(f => f.Ordem)
                .Select(f => f.Url)
                .FirstOrDefault();

            return new LivroResumoDto
            {
                IdLivro = l.IdLivro,
                Titulo = l.Titulo,
                Autor = l.Autor,
                FotoUrl = fotoUrl is null
                    ? null
                    : Request.Absoluta(fotoUrl)
            };
        }).ToList();

        return Ok(dtos);
    }

    private PontoTrocaDto MapToDto(PontoTroca p) => new()
    {
        IdPontoTroca = p.IdTroca,
        Nome = p.Nome,
        Endereco = p.Endereco,
        Tipo = p.Tipo,
        Latitude = p.Latitude.HasValue
            ? (double)p.Latitude.Value
            : null,
        Longitude = p.Longitude.HasValue
            ? (double)p.Longitude.Value
            : null,
        HorarioFuncionamento = p.HorarioFuncionamento,
        InstituicaoNome = p.Instituicao.Nome,
        Descricao = p.Descricao,
        Origem = p.Origem,
        Estado = p.Estado,
        FotoUrl = Request.Absoluta(p.FotoUrl)
    };
}