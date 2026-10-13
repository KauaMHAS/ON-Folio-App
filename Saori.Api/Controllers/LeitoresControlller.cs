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
    private readonly SupabaseStorageService _storage;

    public LeitoresController(SaoriDbContext db, SupabaseStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ===== Perfil =====

    [HttpGet("perfil")]
    public async Task<IActionResult> ObterPerfil()
    {
        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        var minhasNotas = await _db.Avaliacoes.Where(a => a.AvaliadoId == leitor.IdLeitor).Select(a => a.Nota).ToListAsync();

        return Ok(new LeitorDto
        {
            IdLeitor = leitor.IdLeitor,
            Nome = leitor.Nome,
            Email = leitor.Email,
            Bio = leitor.Bio,
            FotoUrl = Request.Absoluta(leitor.FotoUrl),
            BannerUrl = Request.Absoluta(leitor.BannerUrl),
            MediaAvaliacao = minhasNotas.Count == 0 ? null : Math.Round(minhasNotas.Average(), 1),
            TotalAvaliacoes = minhasNotas.Count,
            Estado = leitor.Estado,
        });
    }

    [HttpPut("perfil")]
    public async Task<IActionResult> AtualizarPerfil(AtualizarPerfilRequestDto dto)
    {
        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        if (string.IsNullOrWhiteSpace(dto.Nome) || dto.Nome.Trim().Length < 3)
            return BadRequest(new { erro = "Nome deve ter no mínimo 3 caracteres." });

        leitor.Nome = dto.Nome.Trim();
        leitor.Bio = dto.Bio?.Trim();

        if (!string.IsNullOrWhiteSpace(dto.Estado))
        {
            var uf = Estados.Normalizar(dto.Estado);
            if (uf is null) return BadRequest(new { erro = "Estado inválido." });
            leitor.Estado = uf;
        }
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id}/perfil-publico")]
    public async Task<IActionResult> PerfilPublico(int id)
    {
        var meuId = LeitorIdAtual;

        // Só dá para ver o perfil de quem você tem match (ou o seu próprio)
        var temMatch = await _db.Matches.AnyAsync(m =>
            (m.LeitorAId == meuId && m.LeitorBId == id) ||
            (m.LeitorBId == meuId && m.LeitorAId == id));

        if (!temMatch && id != meuId)
            return Forbid();

        var leitor = await _db.Leitores.FindAsync(id);
        if (leitor is null) return NotFound();

        var livros = await _db.Livros
            .Include(l => l.Fotos)
            .Include(l => l.ListaDesejos)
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

        var notas = await _db.Avaliacoes.Where(a => a.AvaliadoId == id).Select(a => a.Nota).ToListAsync();

        return Ok(new PerfilPublicoDto
        {
            IdLeitor = leitor.IdLeitor,
            Nome = leitor.Nome,
            Bio = leitor.Bio,
            FotoUrl = Request.Absoluta(leitor.FotoUrl),
            BannerUrl = Request.Absoluta(leitor.BannerUrl),
            Idade = idade,
            Online = Presenca.EstaOnline(leitor.UltimoAcesso),
            StatusPresenca = Presenca.Texto(leitor.UltimoAcesso),
            LivrosQuePossui = livros.Select(l => new LivroResumoDto
            {
                IdLivro = l.IdLivro,
                Titulo = l.Titulo,
                Autor = l.Autor,
                FotoUrl = Request.Absoluta(l.Fotos.OrderBy(f => f.Ordem).Select(f => f.Url).FirstOrDefault())
            }).ToList(),
            LivrosQueProcura = interesses.Select(i => new InteresseResumoDto
            {
                Titulo = i.Titulo,
                Autor = i.Autor
            }).ToList(),
            MediaAvaliacao = notas.Count == 0 ? null : Math.Round(notas.Average(), 1),
            TotalAvaliacoes = notas.Count,
        });
    }

    // ===== Foto de perfil =====

    [HttpPost("foto")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> AtualizarFoto([FromForm] IFormFile foto)
    {
        if (foto is null || foto.Length == 0)
            return BadRequest(new { erro = "Nenhuma imagem foi enviada." });

        if (foto.Length > 10 * 1024 * 1024)
            return BadRequest(new { erro = "A imagem deve ter no máximo 10 MB." });

        var extensao = Path.GetExtension(foto.FileName).ToLowerInvariant();
        if (!new[] { ".jpg", ".jpeg", ".png", ".webp" }.Contains(extensao) || !foto.ContentType.StartsWith("image/"))
            return BadRequest(new { erro = "Formato inválido. Use JPG, PNG ou WEBP." });

        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        string novaUrl;
        try { novaUrl = await _storage.UploadAsync(foto, "perfis"); }
        catch (Exception ex) { return StatusCode(502, new { erro = $"Não foi possível enviar a foto: {ex.Message}" }); }

        var antiga = leitor.FotoUrl;
        leitor.FotoUrl = novaUrl;
        await _db.SaveChangesAsync();
        await _storage.ApagarAsync(antiga); // só apaga a antiga depois de salvar a nova

        return Ok(new { fotoUrl = novaUrl });
    }

    // ===== Banner (foto ou GIF) =====

    [HttpPost("banner")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(8 * 1024 * 1024)]
    public async Task<IActionResult> AtualizarBanner([FromForm] IFormFile banner)
    {
        if (banner is null || banner.Length == 0)
            return BadRequest(new { erro = "Nenhuma imagem foi enviada." });

        if (banner.Length > 5 * 1024 * 1024)
            return BadRequest(new { erro = "O banner deve ter no máximo 5 MB." });

        var extensao = Path.GetExtension(banner.FileName).ToLowerInvariant();
        if (!new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" }.Contains(extensao) || !banner.ContentType.StartsWith("image/"))
            return BadRequest(new { erro = "Formato inválido. Use JPG, PNG, WEBP ou GIF." });

        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        string novaUrl;
        try { novaUrl = await _storage.UploadAsync(banner, "banners"); }
        catch (Exception ex) { return StatusCode(502, new { erro = $"Não foi possível enviar o banner: {ex.Message}" }); }

        var antiga = leitor.BannerUrl;
        leitor.BannerUrl = novaUrl;
        await _db.SaveChangesAsync();
        await _storage.ApagarAsync(antiga);

        return Ok(new { bannerUrl = novaUrl });
    }

    [HttpDelete("banner")]
    public async Task<IActionResult> RemoverBanner()
    {
        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        var antiga = leitor.BannerUrl;
        leitor.BannerUrl = null;
        await _db.SaveChangesAsync();
        await _storage.ApagarAsync(antiga);

        return NoContent();
    }

    // ===== Excluir conta =====

    [HttpDelete("conta")]
    public async Task<IActionResult> ExcluirConta()
    {
        var meuId = LeitorIdAtual;
        var leitor = await _db.Leitores.FindAsync(meuId);
        if (leitor is null) return NotFound();

        await using var transacao = await _db.Database.BeginTransactionAsync();

        // Guarda o que existe no Storage para limpar depois
        var lista = await _db.ListasDesejos
            .Include(ld => ld.Livros).ThenInclude(l => l.Fotos)
            .FirstOrDefaultAsync(ld => ld.LeitorId == meuId);

        var urlsParaApagar = new List<string?> { leitor.FotoUrl, leitor.BannerUrl };
        if (lista is not null)
            urlsParaApagar.AddRange(lista.Livros.SelectMany(l => l.Fotos.Select(f => f.Url)));

        var idsLivros = lista?.Livros.Select(l => l.IdLivro).ToList() ?? new List<int>();

        // Matches e o que depende deles
        var meusMatches = await _db.Matches
            .Where(m => m.LeitorAId == meuId || m.LeitorBId == meuId)
            .ToListAsync();
        var idsMatches = meusMatches.Select(m => m.IdMatch).ToList();

        _db.MensagensChat.RemoveRange(await _db.MensagensChat
            .Where(msg => msg.LeitorRemetenteId == meuId || idsMatches.Contains(msg.MatchId))
            .ToListAsync());
        _db.Matches.RemoveRange(meusMatches);

        // Curtidas minhas e as que outras pessoas deram nos meus livros
        _db.Curtidas.RemoveRange(await _db.Curtidas
            .Where(c => c.LeitorId == meuId || idsLivros.Contains(c.LivroId))
            .ToListAsync());

        // Trocas do fluxo antigo
        var trocas = await _db.Trocas
            .Include(t => t.Livros)
            .Where(t => t.LeitorId == meuId || t.LeitorReceptorId == meuId)
            .ToListAsync();
        foreach (var troca in trocas)
            foreach (var livro in troca.Livros) livro.TrocaId = null;
        _db.Trocas.RemoveRange(trocas);

        await _db.SaveChangesAsync();

        // Livros (as fotos saem em cascata) e depois a lista
        if (lista is not null)
        {
            _db.Livros.RemoveRange(lista.Livros);
            await _db.SaveChangesAsync();

            _db.ListasDesejos.Remove(lista);
        }

        // Interesses, preferências, bloqueios e notificações saem em cascata
        _db.Leitores.Remove(leitor);
        await _db.SaveChangesAsync();

        await transacao.CommitAsync();

        foreach (var url in urlsParaApagar) await _storage.ApagarAsync(url);

        return NoContent();
    }
}