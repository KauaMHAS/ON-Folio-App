using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Api.DTOs.PontoTrocaDtos;
using Saori.Api.LivroDtos;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;
using System.Security.Claims;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/livros")]
[Authorize]
public class LivrosController : ControllerBase
{
    private readonly SaoriDbContext _db;
    private readonly SupabaseStorageService _storage;

    public LivrosController(SaoriDbContext db, SupabaseStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Cadastrar([FromForm] CadastrarLivroRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Titulo) || string.IsNullOrWhiteSpace(dto.Autor))
            return BadRequest(new { erro = "Título e autor são obrigatórios." });

        var listaDesejos = await _db.ListasDesejos.FirstOrDefaultAsync(ld => ld.LeitorId == LeitorIdAtual);
        if (listaDesejos is null)
            return BadRequest(new { erro = "Leitor não possui uma lista de livros associada." });

        var livro = new Livro
        {
            Titulo = dto.Titulo.Trim(),
            Autor = dto.Autor.Trim(),
            Genero = dto.Genero?.Trim() ?? string.Empty,
            Estado = dto.Estado?.Trim() ?? string.Empty,
            Idioma = dto.Idioma,
            FaixaEtaria = dto.FaixaEtaria,
            Status = string.Empty,
            StatusLivroId = "Disponivel",
            ListaDesejosId = listaDesejos.Id
        };

        _db.Livros.Add(livro);
        await _db.SaveChangesAsync(); // salva primeiro para ter o IdLivro

        if (dto.Fotos is not null && dto.Fotos.Count > 0)
        {
            try
            {
                for (int i = 0; i < dto.Fotos.Count; i++)
                {
                    var arquivo = dto.Fotos[i];
                    if (arquivo.Length == 0) continue;

                    var url = await _storage.UploadAsync(arquivo, "livros");
                    _db.FotosLivro.Add(new FotoLivro { Url = url, Ordem = i, LivroId = livro.IdLivro });
                }
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                return StatusCode(502, new { erro = $"Livro salvo, mas não foi possível enviar as fotos: {ex.Message}" });
            }
        }

        var livroCompleto = await _db.Livros
            .Include(l => l.Fotos)
            .FirstAsync(l => l.IdLivro == livro.IdLivro);

        return StatusCode(201, MapToDto(livroCompleto));
    }

    [HttpGet("meus")]
    public async Task<IActionResult> MeusLivros()
    {
        var listaDesejos = await _db.ListasDesejos
            .Include(ld => ld.Livros).ThenInclude(l => l.Fotos)
            .FirstOrDefaultAsync(ld => ld.LeitorId == LeitorIdAtual);

        if (listaDesejos is null) return Ok(new List<LivroDto>());

        var ids = listaDesejos.Livros.Select(l => l.IdLivro).ToList();

        // Matches ativos ou concluídos que envolvem algum livro meu
        var matches = await _db.Matches
            .Include(m => m.LeitorA).Include(m => m.LeitorB)
            .Where(m => m.Status == "Aceito" && (ids.Contains(m.LivroAId) || ids.Contains(m.LivroBId)))
            .ToListAsync();

        var dtos = listaDesejos.Livros.Select(livro =>
        {
            var dto = MapToDto(livro);

            var doLivro = matches.Where(m => m.LivroAId == livro.IdLivro || m.LivroBId == livro.IdLivro).ToList();
            var concluido = doLivro.FirstOrDefault(m => m.DataConclusao != null);
            var emAndamento = concluido ?? doLivro.FirstOrDefault();

            if (emAndamento is not null)
            {
                dto.Situacao = concluido is not null ? "Trocado" : "EmTroca";
                dto.TrocandoCom = emAndamento.LivroAId == livro.IdLivro
                    ? emAndamento.LeitorB.Nome
                    : emAndamento.LeitorA.Nome;
            }

            return dto;
        }).ToList();

        return Ok(dtos);
    }

    [HttpPut("{id}/disponibilidade")]
    public async Task<IActionResult> AtualizarDisponibilidade(int id, AtualizarDisponibilidadeRequestDto dto)
    {
        var livro = await _db.Livros.Include(l => l.ListaDesejos).FirstOrDefaultAsync(l => l.IdLivro == id);
        if (livro is null) return NotFound();
        if (livro.ListaDesejos.LeitorId != LeitorIdAtual) return Forbid();

        var statusValido = await _db.StatusLivros.AnyAsync(s => s.StatusLivroId == dto.StatusLivroId);
        if (!statusValido) return BadRequest(new { erro = "Status de disponibilidade inválido." });

        livro.StatusLivroId = dto.StatusLivroId;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id}/ponto-troca")]
    public async Task<IActionResult> DefinirPontoTroca(int id, DeixarLivroRequestDto dto)
    {
        var livro = await _db.Livros
            .Include(l => l.ListaDesejos)
            .FirstOrDefaultAsync(l => l.IdLivro == id);

        if (livro is null) return NotFound();
        if (livro.ListaDesejos.LeitorId != LeitorIdAtual) return Forbid();

        if (dto.IdPontoTroca is not null)
        {
            var pontoExiste = await _db.PontosTroca.AnyAsync(p => p.IdTroca == dto.IdPontoTroca);
            if (!pontoExiste) return BadRequest(new { erro = "Ponto de troca informado não existe." });
        }

        livro.PontoTrocaId = dto.IdPontoTroca;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private LivroDto MapToDto(Livro l) => new()
    {
        IdLivro = l.IdLivro,
        Titulo = l.Titulo,
        Autor = l.Autor,
        Genero = l.Genero,
        Estado = l.Estado,
        StatusLivroId = l.StatusLivroId,
        FotosUrls = l.Fotos
            .OrderBy(f => f.Ordem)
            .Select(f => Request.Absoluta(f.Url)!)
            .ToList()
    };

    [HttpPut("{id}/ofertar")]
    public async Task<IActionResult> Ofertar(int id)
    {
        var livro = await _db.Livros.Include(l => l.ListaDesejos).FirstOrDefaultAsync(l => l.IdLivro == id);
        if (livro is null) return NotFound();
        if (livro.ListaDesejos.LeitorId != LeitorIdAtual) return Forbid();

        if (livro.StatusLivroId != "Disponivel" || livro.TrocaId != null)
            return BadRequest(new { erro = "Esse livro não está disponível para troca." });

        livro.Ofertado = true;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}