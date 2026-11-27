using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.Logica;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

/// <summary>Conquistas de um leitor (no próprio perfil e no perfil público).</summary>
[ApiController]
[Route("api/leitores/{id}/conquistas")]
[Authorize]
public class ConquistasController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public ConquistasController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Listar(int id)
    {
        var meuId = LeitorIdAtual;

        // Mesma regra do perfil público: o meu, ou de quem tenho match (e não me bloqueou)
        if (id != meuId)
        {
            var temMatch = await _db.Matches.AnyAsync(m =>
                (m.LeitorAId == meuId && m.LeitorBId == id) || (m.LeitorBId == meuId && m.LeitorAId == id));
            if (!temMatch) return Forbid();
            if (await _db.BloqueiosUsuario.AnyAsync(b => b.BloqueadorId == id && b.BloqueadoId == meuId))
                return NotFound();
        }

        if (!await _db.Leitores.AnyAsync(l => l.IdLeitor == id)) return NotFound();

        var livros = await _db.Livros.CountAsync(l => l.ListaDesejos.LeitorId == id);

        var meusMatches = _db.Matches.Where(m => m.LeitorAId == id || m.LeitorBId == id);
        var matches = await meusMatches.CountAsync(m => m.Status != "Pendente" && m.Status != "Recusado");

        // Trocas concluídas e os gêneros dos livros que essa pessoa recebeu
        var concluidas = await meusMatches
            .Where(m => m.DataConclusao != null)
            .Select(m => new
            {
                m.IdMatch,
                GeneroRecebido = m.LeitorAId == id ? m.LivroB.Genero : m.LivroA.Genero
            })
            .ToListAsync();

        var generos = concluidas
            .Select(c => c.GeneroRecebido?.Trim().ToLowerInvariant())
            .Where(g => !string.IsNullOrEmpty(g))
            .Distinct()
            .Count();

        // Encontro aceito num ponto parceiro, já realizado, em uma troca concluída
        var idsConcluidas = concluidas.Select(c => c.IdMatch).ToList();
        var encontros = await _db.Encontros.CountAsync(e =>
            idsConcluidas.Contains(e.MatchId) && e.Status == "Aceito" && e.DataHora <= DateTime.UtcNow);

        var notas = await _db.Avaliacoes.Where(a => a.AvaliadoId == id).Select(a => a.Nota).ToListAsync();
        var desejos = await _db.Interesses.CountAsync(i => i.LeitorId == id);

        var conquistas = RegrasConquistas.Calcular(new EstatisticasLeitor(
            LivrosCadastrados: livros,
            TrocasConcluidas: concluidas.Count,
            Matches: matches,
            MediaAvaliacao: notas.Count == 0 ? null : notas.Average(),
            TotalAvaliacoes: notas.Count,
            GenerosRecebidos: generos,
            EncontrosEmBiblioteca: encontros,
            LivrosNaListaDeDesejos: desejos));

        // Conquistadas primeiro, na ordem da lista
        return Ok(conquistas.OrderByDescending(c => c.Conquistada));
    }
}
