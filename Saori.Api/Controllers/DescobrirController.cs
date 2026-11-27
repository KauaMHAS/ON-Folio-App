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

    // URL do Supabase passa direto; caminhos antigos (/uploads/...) ganham o endereço desta API
    private string UrlCompleta(string caminho) => Request.Absoluta(caminho)!;

    // O usuário só participa do Match se tiver ao menos um livro disponível para troca
    private Task<bool> TemLivroDisponivelAsync(int leitorId) =>
        _db.Livros.AnyAsync(l => l.ListaDesejos.LeitorId == leitorId
                                 && l.StatusLivroId == "Disponivel"
                                 && l.TrocaId == null);

    /// <summary>Retorna a pilha de livros para deslizar (os da wishlist vêm primeiro).</summary>
    [HttpGet("feed")]
    public async Task<IActionResult> Feed([FromQuery] int limite = 10)
    {
        var meuId = LeitorIdAtual;

        if (!await TemLivroDisponivelAsync(meuId))
            return Ok(new List<CardLivroDto>()); // sem livro cadastrado, sem feed

        var jaAvaliados = await _db.Curtidas.Where(c => c.LeitorId == meuId).Select(c => c.LivroId).ToListAsync();
        var meusInteresses = await _db.Interesses.Where(i => i.LeitorId == meuId).Select(i => i.Titulo.ToLower()).ToListAsync();

        var generosPreferidos = await _db.PreferenciaGeneros.Where(p => p.LeitorId == meuId).Select(p => p.Genero.ToLower()).ToListAsync();
        var autoresPreferidos = await _db.PreferenciaAutores.Where(p => p.LeitorId == meuId).Select(p => p.Autor.ToLower()).ToListAsync();
        var idiomasPreferidos = await _db.PreferenciaIdiomas.Where(p => p.LeitorId == meuId).Select(p => p.Idioma.ToLower()).ToListAsync();
        var meuLeitor = await _db.Leitores.FindAsync(meuId);
        var faixaEtariaPreferida = meuLeitor?.FaixaEtariaPreferida?.ToLower();

        var bloqueios = await _db.Bloqueios.Where(b => b.LeitorId == meuId).ToListAsync();

        // Usuários bloqueados (eu bloqueei ou me bloquearam): os livros deles somem
        var usuariosBloqueados = await _db.IdsBloqueadosEntreAsync(meuId);

        var candidatos = await _db.Livros
            .Include(l => l.Fotos)
            .Include(l => l.ListaDesejos).ThenInclude(ld => ld.Leitor)
            .Where(l => l.ListaDesejos.LeitorId != meuId
                && l.StatusLivroId == "Disponivel"
                && l.TrocaId == null
                && l.Ofertado
                && !jaAvaliados.Contains(l.IdLivro)
                && !usuariosBloqueados.Contains(l.ListaDesejos.LeitorId))
            .ToListAsync();

        // Filtro rígido: remove livros bloqueados (título ou autor combinando)
        candidatos = candidatos.Where(l => !bloqueios.Any(b =>
            string.Equals(b.Titulo, l.Titulo, StringComparison.OrdinalIgnoreCase) ||
            (b.Autor is not null && string.Equals(b.Autor, l.Autor, StringComparison.OrdinalIgnoreCase))
        )).ToList();

        // Pontuação: cada atributo que bate soma pontos; sem preferências, todos ficam com 0
        // e a ordem cai no aleatório (comportamento "tipo Tinder")
        var pontuados = candidatos.Select(l =>
        {
            int pontos = 0;
            if (meusInteresses.Contains(l.Titulo.ToLower())) pontos += 3; // wishlist pesa mais
            if (generosPreferidos.Contains(l.Genero?.ToLower() ?? "")) pontos += 1;
            if (autoresPreferidos.Contains(l.Autor?.ToLower() ?? "")) pontos += 1;
            if (l.Idioma is not null && idiomasPreferidos.Contains(l.Idioma.ToLower())) pontos += 1;
            if (faixaEtariaPreferida is not null && faixaEtariaPreferida != "todas"
                && l.FaixaEtaria is not null && l.FaixaEtaria.ToLower() == faixaEtariaPreferida) pontos += 1;

            return (Livro: l, Pontos: pontos);
        }).ToList();

        var cards = pontuados
            .OrderByDescending(p => p.Pontos)
            .ThenBy(_ => Guid.NewGuid()) // dentro do mesmo score, ordem aleatória
            .Take(limite)
            .Select(p => new CardLivroDto
            {
                IdLivro = p.Livro.IdLivro,
                Titulo = p.Livro.Titulo,
                Autor = p.Livro.Autor,
                Genero = p.Livro.Genero,
                Estado = p.Livro.Estado,
                Descricao = p.Livro.Descricao,
                FotosUrls = p.Livro.Fotos.OrderBy(f => f.Ordem).Select(f => UrlCompleta(f.Url)).ToList(),
                DonoId = p.Livro.ListaDesejos.LeitorId,
                DonoNome = p.Livro.ListaDesejos.Leitor.Nome,
                EstaNaMinhaWishlist = meusInteresses.Contains(p.Livro.Titulo.ToLower())
            })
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

        // O livro que eu estou oferecendo precisa ser meu e estar disponível
        var meuLivro = dto.IdLivroOferecido is null ? null : await _db.Livros
            .Include(l => l.Fotos)
            .Include(l => l.ListaDesejos)
            .FirstOrDefaultAsync(l => l.IdLivro == dto.IdLivroOferecido
                                      && l.ListaDesejos.LeitorId == meuId
                                      && l.StatusLivroId == "Disponivel"
                                      && l.TrocaId == null);

        if (meuLivro is null)
            return BadRequest(new { erro = "Escolha um dos seus livros disponíveis para oferecer." });



        var livroAlvo = await _db.Livros
            .Include(l => l.Fotos)
            .Include(l => l.ListaDesejos).ThenInclude(ld => ld.Leitor)
            .FirstOrDefaultAsync(l => l.IdLivro == dto.IdLivro);

        if (livroAlvo is null) return NotFound(new { erro = "Livro não encontrado." });

        if (!livroAlvo.Ofertado)
            return BadRequest(new { erro = "Esse livro não está mais disponível para troca." });

        var donoId = livroAlvo.ListaDesejos.LeitorId;
        if (donoId == meuId) return BadRequest(new { erro = "Você não pode curtir seu próprio livro." });

        // Bloqueio em qualquer sentido: o livro "não existe" para essa pessoa
        if (await _db.HaBloqueioEntreAsync(meuId, donoId))
            return BadRequest(new { erro = "Esse livro não está mais disponível para troca." });

        var jaAvaliou = await _db.Curtidas.AnyAsync(c => c.LeitorId == meuId && c.LivroId == dto.IdLivro);
        if (!jaAvaliou)
        {
            _db.Curtidas.Add(new Curtida
            {
                Tipo = dto.Tipo,
                LeitorId = meuId,
                LivroId = dto.IdLivro,
                LivroOferecidoId = meuLivro.IdLivro,
                DataAcao = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        // Só "Like" pode gerar match
        if (dto.Tipo != "Like")
            return Ok(new CurtirResponseDto { DeuMatch = false });

        // Match: o dono do livro já curtiu justamente o livro que eu estou oferecendo
        var elesCurtiramMeuLivro = await _db.Curtidas.AnyAsync(c =>
            c.LeitorId == donoId && c.Tipo == "Like" && c.LivroId == meuLivro.IdLivro);

        if (!elesCurtiramMeuLivro)
            return Ok(new CurtirResponseDto { DeuMatch = false });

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
        await _db.SaveChangesAsync(); // gera o IdMatch

        var meuLeitor = await _db.Leitores.FindAsync(meuId);
        _db.Notificar(meuId, "match", match.IdMatch,
            $"Deu match com {livroAlvo.ListaDesejos.Leitor.Nome}! Vocês já podem conversar.");
        _db.Notificar(donoId, "match", match.IdMatch,
            $"Deu match com {meuLeitor?.Nome}! Vocês já podem conversar.");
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

    [HttpGet("pode-participar")]
    public async Task<IActionResult> PodeParticipar()
    => Ok(new { pode = await TemLivroDisponivelAsync(LeitorIdAtual) });

    /// <summary>Livros que eu passei (✕) e que ainda estão disponíveis.</summary>
    [HttpGet("recusados")]
    public async Task<IActionResult> Recusados()
    {
        var meuId = LeitorIdAtual;

        var curtidas = await _db.Curtidas
            .Where(c => c.LeitorId == meuId && c.Tipo == "Pass"
                        && c.Livro.StatusLivroId == "Disponivel" && c.Livro.Ofertado)
            .OrderByDescending(c => c.DataAcao)
            .Include(c => c.Livro).ThenInclude(l => l.Fotos)
            .Include(c => c.Livro).ThenInclude(l => l.ListaDesejos).ThenInclude(ld => ld.Leitor)
            .Take(50)
            .ToListAsync();

        var cards = curtidas.Select(c => new CardLivroDto
        {
            IdLivro = c.Livro.IdLivro,
            Titulo = c.Livro.Titulo,
            Autor = c.Livro.Autor,
            Genero = c.Livro.Genero,
            Estado = c.Livro.Estado,
            Descricao = c.Livro.Descricao,
            FotosUrls = c.Livro.Fotos.OrderBy(f => f.Ordem).Select(f => UrlCompleta(f.Url)).ToList(),
            DonoId = c.Livro.ListaDesejos.LeitorId,
            DonoNome = c.Livro.ListaDesejos.Leitor.Nome
        }).ToList();

        return Ok(cards);
    }

    /// <summary>Desfaz o ✕: o livro volta a aparecer no feed.</summary>
    [HttpDelete("recusados/{idLivro}")]
    public async Task<IActionResult> Reconsiderar(int idLivro)
    {
        var meuId = LeitorIdAtual;

        var curtida = await _db.Curtidas.FirstOrDefaultAsync(c =>
            c.LeitorId == meuId && c.LivroId == idLivro && c.Tipo == "Pass");
        if (curtida is null) return NotFound();

        _db.Curtidas.Remove(curtida);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}