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
    private readonly IWebHostEnvironment _env;

    public LivrosController(SaoriDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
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
        await _db.SaveChangesAsync(); // salva primeiro pra ter o IdLivro gerado

        if (dto.Fotos is not null && dto.Fotos.Count > 0)
        {
            var pastaUploads = Path.Combine(_env.WebRootPath, "uploads", "livros");
            Directory.CreateDirectory(pastaUploads);

            for (int i = 0; i < dto.Fotos.Count; i++)
            {
                var arquivo = dto.Fotos[i];
                if (arquivo.Length == 0) continue;

                var extensao = Path.GetExtension(arquivo.FileName);
                var nomeArquivo = $"{Guid.NewGuid()}{extensao}";
                var caminhoCompleto = Path.Combine(pastaUploads, nomeArquivo);

                using (var stream = new FileStream(caminhoCompleto, FileMode.Create))
                {
                    await arquivo.CopyToAsync(stream);
                }

                _db.FotosLivro.Add(new FotoLivro
                {
                    Url = $"/uploads/livros/{nomeArquivo}",
                    Ordem = i,
                    LivroId = livro.IdLivro
                });
            }

            await _db.SaveChangesAsync();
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

        return Ok(listaDesejos.Livros.Select(MapToDto).ToList());
    }

    [HttpPut("{id}/disponibilidade")]
    public async Task<IActionResult> AtualizarDisponibilidade(int id, AtualizarDisponibilidadeRequestDto dto)
    {
        var livro = await _db.Livros.FindAsync(id);
        if (livro is null) return NotFound();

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
            .Select(f => $"{Request.Scheme}://{Request.Host}{f.Url}")
            .ToList()
    };
}