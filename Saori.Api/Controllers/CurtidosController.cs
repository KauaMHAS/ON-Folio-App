using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

/// <summary>
/// Livros que eu curti (♥) no Descobrir.
/// Enquanto não deu match, o like pode ser desfeito; depois do match, não.
/// </summary>
[ApiController]
[Route("api/descobrir")]
[Authorize]
public class CurtidosController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public CurtidosController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string UrlCompleta(string caminho) => Request.Absoluta(caminho)!;

    // Existe match meu envolvendo esse livro?
    private Task<bool> TemMatchAsync(int meuId, int idLivro) =>
        _db.Matches.AnyAsync(m =>
            (m.LivroAId == idLivro || m.LivroBId == idLivro) &&
            (m.LeitorAId == meuId || m.LeitorBId == meuId));

    /// <summary>Lista os livros que eu curti, dizendo se cada um já deu match.</summary>
    [HttpGet("curtidos")]
    public async Task<IActionResult> Curtidos()
    {
        var meuId = LeitorIdAtual;

        var curtidas = await _db.Curtidas
            .Where(c => c.LeitorId == meuId && c.Tipo == "Like")
            .OrderByDescending(c => c.DataAcao)
            .Include(c => c.Livro).ThenInclude(l => l.Fotos)
            .Include(c => c.Livro).ThenInclude(l => l.ListaDesejos).ThenInclude(ld => ld.Leitor)
            .Take(50)
            .ToListAsync();

        var idsLivros = curtidas.Select(c => c.LivroId).ToList();

        // Livros (dos que eu curti) que já estão em algum match meu
        var livrosComMatch = await _db.Matches
            .Where(m => (m.LeitorAId == meuId || m.LeitorBId == meuId)
                        && (idsLivros.Contains(m.LivroAId) || idsLivros.Contains(m.LivroBId)))
            .Select(m => new { m.LivroAId, m.LivroBId })
            .ToListAsync();

        var comMatch = livrosComMatch
            .SelectMany(m => new[] { m.LivroAId, m.LivroBId })
            .ToHashSet();

        // Título do livro que eu estava oferecendo quando curti
        // (int?) funciona tanto se LivroOferecidoId for int quanto int?
        var idsOferecidos = curtidas
            .Select(c => (int?)c.LivroOferecidoId)
            .Where(id => id is not null)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var titulosOferecidos = await _db.Livros
            .Where(l => idsOferecidos.Contains(l.IdLivro))
            .ToDictionaryAsync(l => l.IdLivro, l => l.Titulo);

        var lista = curtidas.Select(c => new CurtidoDto
        {
            IdLivro = c.Livro.IdLivro,
            Titulo = c.Livro.Titulo,
            Autor = c.Livro.Autor,
            FotosUrls = c.Livro.Fotos.OrderBy(f => f.Ordem).Select(f => UrlCompleta(f.Url)).ToList(),
            DonoNome = c.Livro.ListaDesejos.Leitor.Nome,
            LivroOferecidoTitulo = (int?)c.LivroOferecidoId is int idOf
                                   && titulosOferecidos.TryGetValue(idOf, out var t) ? t : null,
            TemMatch = comMatch.Contains(c.LivroId),
            DataAcao = c.DataAcao
        }).ToList();

        return Ok(lista);
    }

    /// <summary>Desfaz o ♥. Bloqueado se o livro já deu match.</summary>
    [HttpDelete("curtidos/{idLivro}")]
    public async Task<IActionResult> DesfazerLike(int idLivro)
    {
        var meuId = LeitorIdAtual;

        var curtida = await _db.Curtidas.FirstOrDefaultAsync(c =>
            c.LeitorId == meuId && c.LivroId == idLivro && c.Tipo == "Like");
        if (curtida is null)
            return NotFound(new { erro = "Like não encontrado." });

        if (await TemMatchAsync(meuId, idLivro))
            return Conflict(new { erro = "Esse livro já deu match, então o like não pode ser desfeito." });

        _db.Curtidas.Remove(curtida);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
