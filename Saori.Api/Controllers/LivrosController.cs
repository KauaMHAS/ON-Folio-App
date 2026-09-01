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

        // Todo Leitor tem exatamente 1 ListaDesejos (criada junto com a conta,
        // ou você precisa garantir isso no cadastro do Leitor — ver aviso abaixo)
        var listaDesejos = await _db.ListasDesejos
            .FirstOrDefaultAsync(ld => ld.LeitorId == LeitorIdAtual);

        if (listaDesejos is null)
            return BadRequest(new { erro = "Leitor não possui uma lista de livros associada." });

        string? fotoUrl = null;
        if (dto.Foto is not null && dto.Foto.Length > 0)
        {
            var extensao = Path.GetExtension(dto.Foto.FileName);
            var nomeArquivo = $"{Guid.NewGuid()}{extensao}";
            var pastaUploads = Path.Combine(_env.WebRootPath, "uploads", "livros");
            Directory.CreateDirectory(pastaUploads);
            var caminhoCompleto = Path.Combine(pastaUploads, nomeArquivo);

            using var stream = new FileStream(caminhoCompleto, FileMode.Create);
            await dto.Foto.CopyToAsync(stream);

            fotoUrl = $"/uploads/livros/{nomeArquivo}";
        }

        var livro = new Livro
        {
            Titulo = dto.Titulo.Trim(),
            Autor = dto.Autor.Trim(),
            Genero = dto.Genero?.Trim() ?? string.Empty,
            Estado = dto.Estado?.Trim() ?? string.Empty,
            Status = string.Empty,
            StatusLivroId = "Disponivel",
            ListaDesejosId = listaDesejos.Id,
            FotoUrl = fotoUrl
        };

        _db.Livros.Add(livro);
        await _db.SaveChangesAsync();

        return StatusCode(201, MapToDto(livro));
    }

    [HttpGet("meus")]
    public async Task<IActionResult> MeusLivros()
    {
        var listaDesejos = await _db.ListasDesejos
            .Include(ld => ld.Livros)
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

    private LivroDto MapToDto(Livro l)
    {
        var fotoUrlCompleta = l.FotoUrl is null
            ? null
            : $"{Request.Scheme}://{Request.Host}{l.FotoUrl}";

        return new LivroDto
        {
            IdLivro = l.IdLivro,
            Titulo = l.Titulo,
            Autor = l.Autor,
            Genero = l.Genero,
            Estado = l.Estado,
            StatusLivroId = l.StatusLivroId,
            FotoUrl = fotoUrlCompleta
        };
    }

    [HttpPut("{id}/ponto-troca")]
    public async Task<IActionResult> DefinirPontoTroca(int id, DeixarLivroRequestDto dto)
    {
        var livro = await _db.Livros
            .Include(l => l.ListaDesejos)
            .FirstOrDefaultAsync(l => l.IdLivro == id);

        if (livro is null) return NotFound();
        if (livro.ListaDesejos.LeitorId != LeitorIdAtual)
            return Forbid(); // não deixa mexer no livro de outra pessoa

        if (dto.IdPontoTroca is not null)
        {
            var pontoExiste = await _db.PontosTroca.AnyAsync(p => p.IdTroca == dto.IdPontoTroca);
            if (!pontoExiste) return BadRequest(new { erro = "Ponto de troca informado não existe." });
        }

        livro.PontoTrocaId = dto.IdPontoTroca;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}