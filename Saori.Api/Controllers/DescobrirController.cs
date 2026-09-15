using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/descobrir")]
[Authorize]
public class DescobrirController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public DescobrirController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string UrlCompleta(string caminho) => $"{Request.Scheme}://{Request.Host}{caminho}";

    /// <summary>Retorna a pilha de livros para deslizar (os da wishlist vêm primeiro).</summary>
    [HttpGet("feed")]
    public async Task<IActionResult> Feed([FromQuery] int limite = 10)
    {
        var meuId = LeitorIdAtual;

        var jaAvaliados = await _db.Curtidas
            .Where(c => c.LeitorId == meuId)
            .Select(c => c.LivroId)
            .ToListAsync();

        var meusInteresses = await _db.Interesses
            .Where(i => i.LeitorId == meuId)
            .Select(i => i.Titulo.ToLower())
            .ToListAsync();

        var candidatos = await _db.Livros
            .Include(l => l.Fotos)
            .Include(l => l.ListaDesejos).ThenInclude(ld => ld.Leitor)
            .Where(l => l.ListaDesejos.LeitorId != meuId
                        && l.StatusLivroId == "Disponivel"
                        && l.TrocaId == null
                        && !jaAvaliados.Contains(l.IdLivro))
            .ToListAsync();

        var cards = candidatos
            .Select(l => new CardLivroDto
            {
                IdLivro = l.IdLivro,
                Titulo = l.Titulo,
                Autor = l.Autor,
                Genero = l.Genero,
                Estado = l.Estado,
                Descricao = l.Descricao,
                FotosUrls = l.Fotos.OrderBy(f => f.Ordem).Select(f => UrlCompleta(f.Url)).ToList(),
                DonoId = l.ListaDesejos.LeitorId,
                DonoNome = l.ListaDesejos.Leitor.Nome,
                EstaNaMinhaWishlist = meusInteresses.Contains(l.Titulo.ToLower())
            })
            // Livros que você procura aparecem primeiro na pilha
            .OrderByDescending(c => c.EstaNaMinhaWishlist)
            .ThenBy(_ => Guid.NewGuid())
            .Take(limite)
            .ToList();

        return Ok(cards);
    }

    /// <summary>Registra o like/pass e verifica se houve match mútuo.</summary>
    [HttpPost("curtir")]
    public async Task<IActionResult> Curtir(CurtirRequestDto dto)
    {
        if (dto.Tipo != "Like" && dto.Tipo != "Pass")
            return BadRequest(new { erro = "Tipo deve ser 'Like' ou 'Pass'." });

        var meuId = LeitorIdAtual;

        var livroAlvo = await _db.Livros
            .Include(l => l.Fotos)
            .Include(l => l.ListaDesejos).ThenInclude(ld => ld.Leitor)
            .FirstOrDefaultAsync(l => l.IdLivro == dto.IdLivro);

        if (livroAlvo is null) return NotFound(new { erro = "Livro não encontrado." });

        var donoId = livroAlvo.ListaDesejos.LeitorId;
        if (donoId == meuId) return BadRequest(new { erro = "Você não pode curtir seu próprio livro." });

        var jaAvaliou = await _db.Curtidas.AnyAsync(c => c.LeitorId == meuId && c.LivroId == dto.IdLivro);
        if (!jaAvaliou)
        {
            _db.Curtidas.Add(new Curtida
            {
                Tipo = dto.Tipo,
                LeitorId = meuId,
                LivroId = dto.IdLivro,
                DataAcao = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        // Só "Like" pode gerar match
        if (dto.Tipo != "Like")
            return Ok(new CurtirResponseDto { DeuMatch = false });

        // Ele já curtiu algum livro MEU?
        var meusLivrosIds = await _db.Livros
            .Include(l => l.ListaDesejos)
            .Where(l => l.ListaDesejos.LeitorId == meuId
                        && l.StatusLivroId == "Disponivel"
                        && l.TrocaId == null)
            .Select(l => l.IdLivro)
            .ToListAsync();

        var curtidaDele = await _db.Curtidas
            .Include(c => c.Livro).ThenInclude(l => l.Fotos)
            .Where(c => c.LeitorId == donoId && c.Tipo == "Like" && meusLivrosIds.Contains(c.LivroId))
            .OrderBy(c => c.DataAcao)
            .FirstOrDefaultAsync();

        if (curtidaDele is null)
            return Ok(new CurtirResponseDto { DeuMatch = false });

        // Curtida mútua → cria o match
        var meuLivro = curtidaDele.Livro;

        var jaExiste = await _db.Matches.AnyAsync(m =>
            (m.LivroAId == meuLivro.IdLivro && m.LivroBId == livroAlvo.IdLivro) ||
            (m.LivroAId == livroAlvo.IdLivro && m.LivroBId == meuLivro.IdLivro));

        if (jaExiste)
            return Ok(new CurtirResponseDto { DeuMatch = false });

        var match = new Match
        {
            LeitorAId = meuId,
            LivroAId = meuLivro.IdLivro,
            LeitorBId = donoId,
            LivroBId = livroAlvo.IdLivro,
            Status = "Aceito", // curtida mútua já é aceite dos dois lados
            DataCriacao = DateTime.UtcNow
        };
        _db.Matches.Add(match);

        _db.Notificacoes.Add(new Notificacao
        {
            Mensagem = $"Deu match! Você e {livroAlvo.ListaDesejos.Leitor.Nome} têm interesses em comum.",
            DataEnvio = DateTime.UtcNow,
            Lida = false,
            LeitorId = meuId
        });
        _db.Notificacoes.Add(new Notificacao
        {
            Mensagem = "Deu match! Alguém curtiu seu livro e você curtiu o dele.",
            DataEnvio = DateTime.UtcNow,
            Lida = false,
            LeitorId = donoId
        });

        await _db.SaveChangesAsync();

        return Ok(new CurtirResponseDto
        {
            DeuMatch = true,
            IdMatch = match.IdMatch,
            OutroLeitorNome = livroAlvo.ListaDesejos.Leitor.Nome,
            MeuLivroTitulo = meuLivro.Titulo,
            LivroDeleTitulo = livroAlvo.Titulo,
            MinhaFotoLivroUrl = meuLivro.Fotos.OrderBy(f => f.Ordem).Select(f => UrlCompleta(f.Url)).FirstOrDefault(),
            FotoLivroDeleUrl = livroAlvo.Fotos.OrderBy(f => f.Ordem).Select(f => UrlCompleta(f.Url)).FirstOrDefault()
        });
    }
}