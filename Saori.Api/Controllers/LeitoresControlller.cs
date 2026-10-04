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

    private readonly IWebHostEnvironment _env;

    private const long LimiteBannerBytes = 5 * 1024 * 1024;
    private static readonly string[] ExtensoesBanner = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    private string RaizWeb => _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");



    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private void ApagarArquivo(string? caminhoRelativo)
    {
        if (string.IsNullOrEmpty(caminhoRelativo)) return;
        var completo = Path.Combine(RaizWeb, caminhoRelativo.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(completo)) System.IO.File.Delete(completo);
    }
    public LeitoresController(SaoriDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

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
            FotoUrl = leitor.FotoUrl is null ? null : $"{Request.Scheme}://{Request.Host}{leitor.FotoUrl}",
            BannerUrl = leitor.BannerUrl is null ? null : $"{Request.Scheme}://{Request.Host}{leitor.BannerUrl}"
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
            BannerUrl = leitor.BannerUrl is null ? null : $"{Request.Scheme}://{Request.Host}{leitor.BannerUrl}",
            Online = Presenca.EstaOnline(leitor.UltimoAcesso),
            StatusPresenca = Presenca.Texto(leitor.UltimoAcesso),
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

    [HttpPost("foto")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> AtualizarFoto([FromForm] IFormFile foto)
    {
        if (foto is null || foto.Length == 0)
            return BadRequest(new { erro = "Nenhuma imagem foi enviada." });

        if (foto.Length > 10 * 1024 * 1024)
            return BadRequest(new { erro = "A imagem deve ter no máximo 10 MB." });

        var extensoesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extensao = Path.GetExtension(foto.FileName).ToLowerInvariant();
        if (!extensoesPermitidas.Contains(extensao) || !foto.ContentType.StartsWith("image/"))
            return BadRequest(new { erro = "Formato inválido. Use JPG, PNG ou WEBP." });

        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var pasta = Path.Combine(webRoot, "uploads", "perfis");
        Directory.CreateDirectory(pasta);

        // Apaga a foto anterior pra não acumular arquivos órfãos no servidor
        if (!string.IsNullOrEmpty(leitor.FotoUrl))
        {
            var caminhoAntigo = Path.Combine(webRoot, leitor.FotoUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(caminhoAntigo)) System.IO.File.Delete(caminhoAntigo);
        }

        var nomeArquivo = $"{Guid.NewGuid()}{extensao}";
        using (var stream = new FileStream(Path.Combine(pasta, nomeArquivo), FileMode.Create))
        {
            await foto.CopyToAsync(stream);
        }

        leitor.FotoUrl = $"/uploads/perfis/{nomeArquivo}";
        await _db.SaveChangesAsync();

        return Ok(new { fotoUrl = $"{Request.Scheme}://{Request.Host}{leitor.FotoUrl}" });
    }

    [HttpPost("banner")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(8 * 1024 * 1024)]
    public async Task<IActionResult> AtualizarBanner([FromForm] IFormFile banner)
    {
        if (banner is null || banner.Length == 0)
            return BadRequest(new { erro = "Nenhuma imagem foi enviada." });

        if (banner.Length > LimiteBannerBytes)
            return BadRequest(new { erro = "O banner deve ter no máximo 5 MB." });

        var extensao = Path.GetExtension(banner.FileName).ToLowerInvariant();
        if (!ExtensoesBanner.Contains(extensao) || !banner.ContentType.StartsWith("image/"))
            return BadRequest(new { erro = "Formato inválido. Use JPG, PNG, WEBP ou GIF." });

        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        var pasta = Path.Combine(RaizWeb, "uploads", "banners");
        Directory.CreateDirectory(pasta);

        var nome = $"{Guid.NewGuid()}{extensao}";
        await using (var stream = new FileStream(Path.Combine(pasta, nome), FileMode.Create))
        {
            await banner.CopyToAsync(stream);
        }

        var antigo = leitor.BannerUrl;
        leitor.BannerUrl = $"/uploads/banners/{nome}";
        await _db.SaveChangesAsync();
        ApagarArquivo(antigo); // só apaga o antigo depois de salvar o novo

        return Ok(new { bannerUrl = $"{Request.Scheme}://{Request.Host}{leitor.BannerUrl}" });
    }

    [HttpDelete("banner")]
    public async Task<IActionResult> RemoverBanner()
    {
        var leitor = await _db.Leitores.FindAsync(LeitorIdAtual);
        if (leitor is null) return NotFound();

        var antigo = leitor.BannerUrl;
        leitor.BannerUrl = null;
        await _db.SaveChangesAsync();
        ApagarArquivo(antigo);

        return NoContent();
    }
}