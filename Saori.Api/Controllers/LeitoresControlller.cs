using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Api.DTOs.PontoTrocaDtos;
using Saori.Infrastructure.Data;
using System.Security.Claims;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/leitores")]
[Authorize]
public class LeitoresController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public LeitoresController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("perfil")]
    public async Task<IActionResult> ObterPerfil()
    {
        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        return Ok(new LeitorDto
        {
            IdLeitor = leitor.IdLeitor,
            Nome = leitor.Nome,
            Email = leitor.Email,
            Bio = leitor.Bio,
            FotoUrl = leitor.FotoUrl is null ? null : $"{Request.Scheme}://{Request.Host}{leitor.FotoUrl}"
        });
    }


    [HttpPut("perfil")]
    public async Task<IActionResult> AtualizarPerfil(AtualizarPerfilRequestDto dto)
    {
        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        if (string.IsNullOrWhiteSpace(dto.Nome) || dto.Nome.Length < 3)
            return BadRequest(new { erro = "Nome deve ter no mínimo 3 caracteres." });

        leitor.Nome = dto.Nome.Trim();
        leitor.Bio = dto.Bio?.Trim();
        await _db.SaveChangesAsync();
        return NoContent();
    }
    [HttpGet("{id}/perfil-publico")]
    public async Task<IActionResult> PerfilPublico(int id)
    {
        var meuId = LeitorIdAtual;

        // Só dá pra ver o perfil de quem você tem match
        var temMatch = await _db.Matches.AnyAsync(m =>
            (m.LeitorAId == meuId && m.LeitorBId == id) ||
            (m.LeitorBId == meuId && m.LeitorAId == id));

        if (!temMatch && id != meuId)
            return Forbid();

        var leitor = await _db.Leitores.FindAsync(id);
        if (leitor is null) return NotFound();

        var livros = await _db.Livros
            .Include(l => l.Fotos).Include(l => l.ListaDesejos)
            .Where(l => l.ListaDesejos.LeitorId == id && l.StatusLivroId == "Disponivel")
            .Take(9)
            .ToListAsync();

        var interesses = await _db.Interesses
            .Where(i => i.LeitorId == id)
            .OrderByDescending(i => i.DataAdicionado)
            .Take(9)
            .ToListAsync();

        int? idade = leitor.DataNascimento is null
            ? null
            : (int)((DateTime.UtcNow - leitor.DataNascimento.Value).TotalDays / 365.25);

        return Ok(new PerfilPublicoDto
        {
            IdLeitor = leitor.IdLeitor,
            Nome = leitor.Nome,
            Bio = leitor.Bio,
            FotoUrl = leitor.FotoUrl is null ? null : $"{Request.Scheme}://{Request.Host}{leitor.FotoUrl}",
            Idade = idade,
            LivrosQuePossui = livros.Select(l => new LivroResumoDto
            {
                IdLivro = l.IdLivro,
                Titulo = l.Titulo,
                Autor = l.Autor,
                FotoUrl = l.Fotos.OrderBy(f => f.Ordem)
                    .Select(f => $"{Request.Scheme}://{Request.Host}{f.Url}").FirstOrDefault()
            }).ToList(),
            LivrosQueProcura = interesses.Select(i => new InteresseResumoDto
            {
                Titulo = i.Titulo,
                Autor = i.Autor
            }).ToList()
        });
    }

    [HttpDelete("conta")]
    public async Task<IActionResult> ExcluirConta()
    {
        var meuId = LeitorIdAtual;

        // Ordem importa: algumas FKs são "Restrict" (não apagam em cascata sozinhas),
        // então limpamos manualmente antes de remover o Leitor.
        var meusMatches = await _db.Matches.Where(m => m.LeitorAId == meuId || m.LeitorBId == meuId).ToListAsync();
        var idsMatches = meusMatches.Select(m => m.IdMatch).ToList();

        var mensagens = await _db.MensagensChat
            .Where(msg => msg.LeitorRemetenteId == meuId || idsMatches.Contains(msg.MatchId))
            .ToListAsync();
        _db.MensagensChat.RemoveRange(mensagens);

        _db.Matches.RemoveRange(meusMatches);

        var curtidas = await _db.Curtidas.Where(c => c.LeitorId == meuId).ToListAsync();
        _db.Curtidas.RemoveRange(curtidas);

        var trocas = await _db.Trocas
            .Include(t => t.Livros)
            .Where(t => t.LeitorId == meuId || t.LeitorReceptorId == meuId)
            .ToListAsync();
        foreach (var troca in trocas)
            foreach (var livro in troca.Livros) livro.TrocaId = null;
        _db.Trocas.RemoveRange(trocas);
        await _db.SaveChangesAsync();

        var listaDesejos = await _db.ListasDesejos
            .Include(ld => ld.Livros)
            .FirstOrDefaultAsync(ld => ld.LeitorId == meuId);

        if (listaDesejos is not null)
        {
            _db.Livros.RemoveRange(listaDesejos.Livros);
            await _db.SaveChangesAsync();
            _db.ListasDesejos.Remove(listaDesejos);
        }

        var leitor = await _db.Leitores.FindAsync(meuId);
        if (leitor is not null) _db.Leitores.Remove(leitor);

        await _db.SaveChangesAsync();
        return NoContent();
    }
}