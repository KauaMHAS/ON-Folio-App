using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

// Rotas novas da área de administração do site (painel, usuários e "Reconsiderar").
// Fica separado do controller de admin que já existe: os dois usam o prefixo api/admin.
[ApiController]
[Route("api/admin")]
[Authorize]
public class AdminPainelController : ControllerBase
{
    private readonly SaoriDbContext _db;

    public AdminPainelController(SaoriDbContext db) => _db = db;

    private async Task<bool> EhAdminAsync()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var id)
            && await _db.Leitores.AnyAsync(l => l.IdLeitor == id && l.EhAdmin);
    }

    // ===== Painel =====

    [HttpGet("resumo")]
    public async Task<IActionResult> Resumo()
    {
        if (!await EhAdminAsync()) return Forbid();

        // As datas são filtradas em memória para não depender do tipo da coluna no banco
        var acessos = await _db.Leitores.Select(l => l.UltimoAcesso).ToListAsync();
        var semana = DateTime.UtcNow.AddDays(-7);

        var statusContas = await _db.ContasBiblioteca
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Total = g.Count() })
            .ToListAsync();
        int Contas(string s) => statusContas.FirstOrDefault(x => x.Status == s)?.Total ?? 0;

        var encontrosAceitos = await _db.Encontros
            .Where(e => e.Status == "Aceito")
            .Select(e => e.DataHora)
            .ToListAsync();
        var agora = DateTime.UtcNow;

        var porEstado = await _db.Leitores
            .GroupBy(l => l.Estado)
            .Select(g => new { Estado = g.Key, Total = g.Count() })
            .OrderByDescending(x => x.Total)
            .ToListAsync();

        return Ok(new ResumoAdminDto
        {
            Leitores = acessos.Count,
            LeitoresAtivos7Dias = acessos.Count(a => a.HasValue && a.Value >= semana),
            Livros = await _db.Livros.CountAsync(),
            LivrosOfertados = await _db.Livros.CountAsync(l => l.Ofertado),
            Matches = await _db.Matches.CountAsync(),
            MatchesConcluidos = await _db.Matches.CountAsync(m => m.DataConclusao != null),
            EncontrosProximos = encontrosAceitos.Count(d => d >= agora),
            EncontrosRealizados = encontrosAceitos.Count(d => d < agora),
            BibliotecasPendentes = Contas("Pendente"),
            BibliotecasAprovadas = Contas("Aprovada"),
            BibliotecasRecusadas = Contas("Recusada"),
            LeitoresPorEstado = porEstado
                .Select(x => new ContagemEstadoDto { Estado = x.Estado, Total = x.Total })
                .ToList()
        });
    }

    // ===== Usuários (leitores do app) =====

    [HttpGet("leitores")]
    public async Task<IActionResult> Leitores([FromQuery] string? busca, [FromQuery] string? estado)
    {
        if (!await EhAdminAsync()) return Forbid();

        var consulta = _db.Leitores.AsQueryable();

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim().ToLower();
            consulta = consulta.Where(l => l.Nome.ToLower().Contains(termo) || l.Email.ToLower().Contains(termo));
        }

        if (estado == "sem")
            consulta = consulta.Where(l => l.Estado == null);
        else if (!string.IsNullOrWhiteSpace(estado))
            consulta = consulta.Where(l => l.Estado == estado.Trim().ToUpper());

        var lista = await consulta
            .OrderBy(l => l.Nome)
            .Take(500)
            .Select(l => new
            {
                l.IdLeitor,
                l.Nome,
                l.Email,
                l.Estado,
                l.FotoUrl,
                l.EhAdmin,
                l.UltimoAcesso,
                Livros = _db.Livros.Count(b => b.ListaDesejos.LeitorId == l.IdLeitor),
                Matches = _db.Matches.Count(m => m.LeitorAId == l.IdLeitor || m.LeitorBId == l.IdLeitor)
            })
            .ToListAsync();

        return Ok(lista.Select(l => new LeitorAdminDto
        {
            IdLeitor = l.IdLeitor,
            Nome = l.Nome,
            Email = l.Email,
            Estado = l.Estado,
            FotoUrl = Request.Absoluta(l.FotoUrl),
            EhAdmin = l.EhAdmin,
            UltimoAcesso = l.UltimoAcesso,
            TotalLivros = l.Livros,
            TotalMatches = l.Matches
        }));
    }

    [HttpGet("leitores/{id:int}")]
    public async Task<IActionResult> Leitor(int id)
    {
        if (!await EhAdminAsync()) return Forbid();

        var leitor = await _db.Leitores.FirstOrDefaultAsync(l => l.IdLeitor == id);
        if (leitor is null) return NotFound(new { erro = "Usuário não encontrado." });

        var livros = await _db.Livros
            .Include(l => l.Fotos)
            .Where(l => l.ListaDesejos.LeitorId == id)
            .OrderBy(l => l.Titulo)
            .ToListAsync();

        var nomesPontos = await _db.PontosTroca
            .Select(p => new { p.IdTroca, p.Nome })
            .ToDictionaryAsync(p => p.IdTroca, p => p.Nome);

        var matches = await _db.Matches
            .Where(m => m.LeitorAId == id || m.LeitorBId == id)
            .Select(m => new { m.DataConclusao })
            .ToListAsync();

        var encontros = await _db.Encontros
            .Where(e => e.Match.LeitorAId == id || e.Match.LeitorBId == id)
            .OrderByDescending(e => e.DataHora)
            .Take(20)
            .Select(e => new EncontroLeitorAdminDto
            {
                IdEncontro = e.IdEncontro,
                DataHora = e.DataHora,
                Status = e.Status,
                Local = e.PontoTroca.Nome,
                LivroA = e.Match.LivroA.Titulo,
                LivroB = e.Match.LivroB.Titulo
            })
            .ToListAsync();

        return Ok(new LeitorDetalheAdminDto
        {
            IdLeitor = leitor.IdLeitor,
            Nome = leitor.Nome,
            Email = leitor.Email,
            Estado = leitor.Estado,
            Bio = leitor.Bio,
            FotoUrl = Request.Absoluta(leitor.FotoUrl),
            EhAdmin = leitor.EhAdmin,
            UltimoAcesso = leitor.UltimoAcesso,
            TotalMatches = matches.Count,
            MatchesConcluidos = matches.Count(m => m.DataConclusao != null),
            Livros = livros.Select(l =>
            {
                var foto = l.Fotos.OrderBy(f => f.Ordem).Select(f => f.Url).FirstOrDefault();
                return new LivroLeitorAdminDto
                {
                    IdLivro = l.IdLivro,
                    Titulo = l.Titulo,
                    Autor = l.Autor,
                    Ofertado = l.Ofertado,
                    FotoUrl = foto is null ? null : Request.Absoluta(foto),
                    PontoTroca = l.PontoTrocaId is int p && nomesPontos.TryGetValue(p, out var nome) ? nome : null
                };
            }).ToList(),
            Encontros = encontros
        });
    }

    // ===== Bibliotecas =====

    // Matches das pessoas que marcaram encontro nesta biblioteca
    [HttpGet("bibliotecas/{id:int}/matches")]
    public async Task<IActionResult> MatchesDaBiblioteca(int id)
    {
        if (!await EhAdminAsync()) return Forbid();

        var conta = await _db.ContasBiblioteca.FindAsync(id);
        if (conta is null) return NotFound(new { erro = "Cadastro não encontrado." });

        var encontros = await _db.Encontros
            .Where(e => e.PontoTrocaId == conta.PontoTrocaId)
            .OrderByDescending(e => e.DataHora)
            .Take(200)
            .Select(e => new
            {
                e.IdEncontro,
                e.MatchId,
                e.DataHora,
                e.Status,
                e.Match.LeitorAId,
                e.Match.LeitorBId,
                LivroA = e.Match.LivroA.Titulo,
                LivroB = e.Match.LivroB.Titulo,
                Concluido = e.Match.DataConclusao != null
            })
            .ToListAsync();

        // Nomes dos leitores em uma consulta só
        var ids = encontros.SelectMany(e => new[] { e.LeitorAId, e.LeitorBId }).Distinct().ToList();
        var nomes = await _db.Leitores
            .Where(l => ids.Contains(l.IdLeitor))
            .ToDictionaryAsync(l => l.IdLeitor, l => l.Nome);
        string Nome(int idLeitor) => nomes.TryGetValue(idLeitor, out var n) ? n : "Usuário removido";

        var agora = DateTime.UtcNow;
        var lista = encontros.Select(e => new MatchBibliotecaAdminDto
        {
            IdEncontro = e.IdEncontro,
            IdMatch = e.MatchId,
            DataHora = e.DataHora,
            Status = e.Status,
            Concluido = e.Concluido,
            LeitorAId = e.LeitorAId,
            LeitorA = Nome(e.LeitorAId),
            LeitorBId = e.LeitorBId,
            LeitorB = Nome(e.LeitorBId),
            LivroA = e.LivroA,
            LivroB = e.LivroB
        }).ToList();

        return Ok(new MatchesBibliotecaAdminDto
        {
            Total = lista.Count,
            Proximos = lista.Count(e => e.Status == "Aceito" && e.DataHora >= agora),
            Realizados = lista.Count(e => e.Status == "Aceito" && e.DataHora < agora),
            Concluidos = lista.Where(e => e.Concluido).Select(e => e.IdMatch).Distinct().Count(),
            Encontros = lista
        });
    }

    // Devolve um cadastro recusado para a fila de pendentes
    [HttpPost("bibliotecas/{id:int}/reconsiderar")]
    public async Task<IActionResult> Reconsiderar(int id)
    {
        if (!await EhAdminAsync()) return Forbid();

        var conta = await _db.ContasBiblioteca.FindAsync(id);
        if (conta is null) return NotFound(new { erro = "Cadastro não encontrado." });
        if (conta.Status != "Recusada")
            return Conflict(new { erro = "Só cadastros recusados podem ser reconsiderados." });

        conta.Status = "Pendente";
        conta.MotivoRecusa = null;

        var ponto = await _db.PontosTroca.FindAsync(conta.PontoTrocaId);
        if (ponto is not null) ponto.Ativo = false; // só volta ao app depois de aprovado

        await _db.SaveChangesAsync();
        return NoContent();
    }
}
