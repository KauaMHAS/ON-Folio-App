using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Api.DTOs.MatchDtos;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;
using System.Security.Claims;
using static Saori.Api.DTOs.MatchDtos.MatchDto;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/match")]
[Authorize]
public class MatchController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public MatchController(SaoriDbContext db) => _db = db;

    private int LeitorIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static bool TituloBate(string? a, string? b) =>
        string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

    private async Task<int> IdStatusTrocaPorDescricaoAsync(string descricao)
    {
        var status = await _db.StatusTrocas.FirstAsync(s => s.Descricao == descricao);
        return status.IdStatusTroca;
    }

    private string UrlCompleta(string caminho) => Request.Absoluta(caminho)!;

    private static string FormatarTempo(TimeSpan diff) => diff.TotalMinutes switch
    {
        < 1 => "agora",
        < 60 => $"{(int)diff.TotalMinutes} min",
        < 1440 => $"{(int)diff.TotalHours} h",
        < 10080 => $"{(int)diff.TotalDays} d",
        _ => $"{(int)(diff.TotalDays / 7)} sem"
    };

    // ===== Busca automática (fluxo antigo) =====

    [HttpPost("buscar")]
    public async Task<IActionResult> Buscar()
    {
        var meuId = LeitorIdAtual;

        var meusLivros = await _db.Livros
            .Include(l => l.ListaDesejos)
            .Where(l => l.ListaDesejos.LeitorId == meuId && l.StatusLivroId == "Disponivel")
            .ToListAsync();

        var meusInteresses = await _db.Interesses
            .Where(i => i.LeitorId == meuId)
            .ToListAsync();

        var livrosDeOutros = await _db.Livros
            .Include(l => l.ListaDesejos)
            .Where(l => l.ListaDesejos.LeitorId != meuId && l.StatusLivroId == "Disponivel")
            .ToListAsync();

        var livrosQueEuQuero = livrosDeOutros
            .Where(l => meusInteresses.Any(i => TituloBate(i.Titulo, l.Titulo)))
            .ToList();

        int novos = 0;

        foreach (var livroAlvo in livrosQueEuQuero)
        {
            var donoId = livroAlvo.ListaDesejos.LeitorId;

            var interessesDoOutro = await _db.Interesses
                .Where(i => i.LeitorId == donoId)
                .ToListAsync();

            var meuLivroQueEleQuer = meusLivros.FirstOrDefault(ml =>
                interessesDoOutro.Any(i => TituloBate(i.Titulo, ml.Titulo)));

            if (meuLivroQueEleQuer is null) continue;

            var jaExiste = await _db.Matches.AnyAsync(m =>
                (m.LivroAId == meuLivroQueEleQuer.IdLivro && m.LivroBId == livroAlvo.IdLivro) ||
                (m.LivroAId == livroAlvo.IdLivro && m.LivroBId == meuLivroQueEleQuer.IdLivro));

            if (jaExiste) continue;

            _db.Matches.Add(new Match
            {
                LeitorAId = meuId,
                LivroAId = meuLivroQueEleQuer.IdLivro,
                LeitorBId = donoId,
                LivroBId = livroAlvo.IdLivro,
                Status = "Pendente"
            });

            _db.Notificacoes.Add(new Notificacao
            {
                Mensagem = $"Encontramos um match! Alguém quer seu livro \"{meuLivroQueEleQuer.Titulo}\" e tem \"{livroAlvo.Titulo}\", que você procura.",
                DataEnvio = DateTime.UtcNow,
                Lida = false,
                LeitorId = meuId
            });

            _db.Notificacoes.Add(new Notificacao
            {
                Mensagem = $"Encontramos um match! Alguém quer seu livro \"{livroAlvo.Titulo}\" e tem \"{meuLivroQueEleQuer.Titulo}\", que você procura.",
                DataEnvio = DateTime.UtcNow,
                Lida = false,
                LeitorId = donoId
            });

            novos++;
        }

        await _db.SaveChangesAsync();
        return Ok(new { novosMatches = novos });
    }

    // ===== Lista de matches (Conversas e Finalizadas) =====

    [HttpGet("meus")]
    public async Task<IActionResult> MeusMatches()
    {
        var meuId = LeitorIdAtual;

        var matches = await _db.Matches
            .Include(m => m.LeitorA).Include(m => m.LeitorB)
            .Include(m => m.LivroA).ThenInclude(l => l.Fotos)
            .Include(m => m.LivroB).ThenInclude(l => l.Fotos)
            .Where(m => ((m.LeitorAId == meuId && !m.OcultoA) || (m.LeitorBId == meuId && !m.OcultoB))
                        && (m.Status == "Aceito" || (m.Status == "Cancelado" && m.CanceladoPorId != null)))
            .OrderBy(m => m.Status == "Cancelado")   // ativos primeiro, cancelados no fim
            .ThenByDescending(m => m.DataCriacao)
            .ToListAsync();

        var idsComMensagem = await _db.MensagensChat.Select(msg => msg.MatchId).Distinct().ToListAsync();

        var idsDosMatches = matches.Select(m => m.IdMatch).ToList();
        var minhasAvaliacoes = await _db.Avaliacoes
            .Where(a => a.AvaliadorId == meuId && idsDosMatches.Contains(a.MatchId))
            .ToDictionaryAsync(a => a.MatchId);

        // Mensagens não lidas por conversa: vem da notificação de mensagem agrupada
        // (ela é marcada como lida quando a pessoa abre o chat)
        var naoLidas = await _db.Notificacoes
            .Where(n => n.LeitorId == meuId && n.Tipo == "mensagem" && !n.Lida
                        && n.ReferenciaId != null && idsDosMatches.Contains(n.ReferenciaId.Value))
            .GroupBy(n => n.ReferenciaId!.Value)
            .Select(g => new { IdMatch = g.Key, Total = g.Sum(n => n.Quantidade) })
            .ToDictionaryAsync(x => x.IdMatch, x => x.Total);

        var dtos = matches.Select(m =>
        {
            bool souA = m.LeitorAId == meuId;
            var outro = souA ? m.LeitorB : m.LeitorA;
            var livroDele = souA ? m.LivroB : m.LivroA;
            var meuLivro = souA ? m.LivroA : m.LivroB;
            minhasAvaliacoes.TryGetValue(m.IdMatch, out var avaliacao);

            return new MatchDto
            {
                IdMatch = m.IdMatch,
                Status = m.Status,
                DataCriacao = m.DataCriacao,
                OutroLeitorId = outro.IdLeitor,
                OutroLeitorNome = outro.Nome,
                OutroLeitorFotoUrl = outro.FotoUrl is null ? null : UrlCompleta(outro.FotoUrl),
                LivroQueEuOfereco = meuLivro.Titulo,
                LivroQueEuGanho = livroDele.Titulo,
                AutorLivroQueEuOfereco = meuLivro.Autor,
                AutorLivroQueEuGanho = livroDele.Autor,
                CapaLivroQueEuGanho = livroDele.Fotos.OrderBy(f => f.Ordem).Select(f => UrlCompleta(f.Url)).FirstOrDefault(),
                CapaLivroQueEuOfereco = meuLivro.Fotos.OrderBy(f => f.Ordem).Select(f => UrlCompleta(f.Url)).FirstOrDefault(),
                TemMensagens = idsComMensagem.Contains(m.IdMatch),
                TempoRelativo = FormatarTempo(DateTime.UtcNow - m.DataCriacao),
                Concluida = m.DataConclusao != null,
                DataConclusao = m.DataConclusao,
                ConfirmouEu = souA ? m.ConfirmouA : m.ConfirmouB,
                ConfirmouOutro = souA ? m.ConfirmouB : m.ConfirmouA,
                MinhaNota = avaliacao?.Nota,
                MeuComentario = avaliacao?.Comentario,
                Cancelado = m.Status == "Cancelado",
                CanceladoPorMim = m.Status == "Cancelado" && m.CanceladoPorId == meuId,
                NaoLidas = m.Status == "Cancelado" ? 0 : naoLidas.GetValueOrDefault(m.IdMatch)
            };
        });

        return Ok(dtos);
    }

    // ===== Responder (aceitar / recusar / cancelar) =====

    [HttpPut("{id}/responder")]
    public async Task<IActionResult> Responder(int id, ResponderMatchRequestDto dto)
    {
        var statusValidos = new[] { "Aceito", "Recusado", "Cancelado" };
        if (!statusValidos.Contains(dto.Status))
            return BadRequest(new { erro = "Status deve ser 'Aceito', 'Recusado' ou 'Cancelado'." });

        var meuId = LeitorIdAtual;
        var match = await _db.Matches.FindAsync(id);

        if (match is null || (match.LeitorAId != meuId && match.LeitorBId != meuId))
            return NotFound();

        match.Status = dto.Status;
        if (dto.Status == "Cancelado") match.CanceladoPorId = meuId;

        // Se o match foi recusado ou cancelado (mesmo depois de já aceito),
        // desfaz também qualquer Troca que já tinha nascido dele
        if (dto.Status == "Recusado" || dto.Status == "Cancelado")
        {
            await DesfazerTrocasDoMatchAsync(match);

            // Avisos de confirmação deste match perdem o sentido
            _db.Notificacoes.RemoveRange(await _db.Notificacoes
                .Where(n => n.Tipo == "confirmacao" && n.ReferenciaId == id)
                .ToListAsync());

            var outroLeitorId = match.LeitorAId == meuId ? match.LeitorBId : match.LeitorAId;
            _db.Notificar(outroLeitorId, "geral", null, "Um match que você tinha foi cancelado.");
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Desfaz qualquer Troca (não concluída) que tenha nascido deste match e libera os livros
    private async Task DesfazerTrocasDoMatchAsync(Match match)
    {
        var livrosDoMatch = await _db.Livros
            .Where(l => (l.IdLivro == match.LivroAId || l.IdLivro == match.LivroBId) && l.TrocaId != null)
            .ToListAsync();

        var idsTroca = livrosDoMatch.Select(l => l.TrocaId!.Value).Distinct().ToList();
        if (idsTroca.Count == 0) return;

        var trocasRelacionadas = await _db.Trocas
            .Include(t => t.StatusTroca)
            .Include(t => t.Livros)
            .Where(t => idsTroca.Contains(t.IdTroca))
            .ToListAsync();

        var idStatusCancelada = await IdStatusTrocaPorDescricaoAsync("Cancelada");

        foreach (var troca in trocasRelacionadas)
        {
            if (troca.StatusTroca.Descricao == "Concluida") continue; // não desfaz troca já finalizada

            troca.IdStatusTroca = idStatusCancelada;
            foreach (var livro in troca.Livros) livro.TrocaId = null; // libera os livros de novo
        }
    }

    // ===== Cancelar match (por uma das pessoas) =====

    [HttpPost("{id}/cancelar")]
    public async Task<IActionResult> Cancelar(int id)
    {
        var match = await CarregarMatchDoUsuarioAsync(id);
        if (match is null) return NotFound();

        if (match.DataConclusao != null)
            return Conflict(new { erro = "Essa troca já foi concluída e não pode mais ser cancelada." });
        if (match.Status != "Aceito")
            return Conflict(new { erro = "Esse match já foi cancelado." });

        var meuId = LeitorIdAtual;
        var souA = match.LeitorAId == meuId;
        var outroId = souA ? match.LeitorBId : match.LeitorAId;
        var meuNome = (souA ? match.LeitorA : match.LeitorB).Nome;
        var meuLivro = (souA ? match.LivroA : match.LivroB).Titulo;
        var livroDele = (souA ? match.LivroB : match.LivroA).Titulo;

        match.Status = "Cancelado";
        match.CanceladoPorId = meuId;
        match.ConfirmouA = false;
        match.ConfirmouB = false;

        await DesfazerTrocasDoMatchAsync(match);

        // Encontros propostos ou combinados deixam de valer
        var encontros = await _db.Encontros
            .Where(e => e.MatchId == id && (e.Status == "Proposto" || e.Status == "Aceito"))
            .ToListAsync();
        foreach (var e in encontros)
        {
            e.Status = "Cancelado";
            e.DataResposta = DateTime.UtcNow;
        }

        // Avisos desta conversa (confirmação, encontro, mensagens) perdem o sentido
        _db.Notificacoes.RemoveRange(await _db.Notificacoes
            .Where(n => n.ReferenciaId == id &&
                        (n.Tipo == "confirmacao" || n.Tipo == "encontro" || n.Tipo == "mensagem" || n.Tipo == "match"))
            .ToListAsync());

        // Tipo "geral" e sem referência: tocar na notificação não abre o chat encerrado
        _db.Notificar(outroId, "geral", null,
            $"{meuNome} cancelou o match. A troca de \"{livroDele}\" por \"{meuLivro}\" não vai mais acontecer.");

        await _db.SaveChangesAsync();
        return Ok(MapConfirmacao(match));
    }

    // ===== Apagar conversa (só da minha lista) =====
    // Permitido em match cancelado, ou em troca concluída que eu já avaliei.

    [HttpDelete("{id}")]
    public async Task<IActionResult> ApagarDaLista(int id)
    {
        var meuId = LeitorIdAtual;
        var match = await _db.Matches.FirstOrDefaultAsync(m => m.IdMatch == id);
        if (match is null || (match.LeitorAId != meuId && match.LeitorBId != meuId))
            return NotFound();

        var cancelado = match.Status == "Cancelado";
        var concluida = match.DataConclusao != null;

        if (!cancelado && !concluida)
            return Conflict(new { erro = "Só dá para apagar conversas de matches cancelados ou trocas finalizadas." });

        if (concluida && !cancelado &&
            !await _db.Avaliacoes.AnyAsync(a => a.MatchId == id && a.AvaliadorId == meuId))
            return Conflict(new { erro = "Avalie a troca antes de apagar a conversa." });

        if (match.LeitorAId == meuId) match.OcultoA = true;
        else match.OcultoB = true;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ===== Confirmação da troca (os dois precisam confirmar) =====

    private async Task<Match?> CarregarMatchDoUsuarioAsync(int id)
    {
        var meuId = LeitorIdAtual;
        var match = await _db.Matches
            .Include(m => m.LeitorA).Include(m => m.LeitorB)
            .Include(m => m.LivroA).Include(m => m.LivroB)
            .FirstOrDefaultAsync(m => m.IdMatch == id);

        if (match is null || (match.LeitorAId != meuId && match.LeitorBId != meuId)) return null;
        return match;
    }

    private ConfirmacaoTrocaDto MapConfirmacao(Match m)
    {
        bool souA = m.LeitorAId == LeitorIdAtual;
        return new ConfirmacaoTrocaDto
        {
            IdMatch = m.IdMatch,
            Concluida = m.DataConclusao != null,
            ConfirmouEu = souA ? m.ConfirmouA : m.ConfirmouB,
            ConfirmouOutro = souA ? m.ConfirmouB : m.ConfirmouA,
            MeuLivro = (souA ? m.LivroA : m.LivroB).Titulo,
            LivroDele = (souA ? m.LivroB : m.LivroA).Titulo,
            OutroNome = (souA ? m.LeitorB : m.LeitorA).Nome,
            Cancelado = m.Status == "Cancelado",
            CanceladoPorMim = m.Status == "Cancelado" && m.CanceladoPorId == LeitorIdAtual
        };
    }

    [HttpGet("{id}/confirmacao")]
    public async Task<IActionResult> Confirmacao(int id)
    {
        var match = await CarregarMatchDoUsuarioAsync(id);
        return match is null ? NotFound() : Ok(MapConfirmacao(match));
    }

    [HttpPost("{id}/confirmar-troca")]
    public async Task<IActionResult> ConfirmarTroca(int id)
    {
        var match = await CarregarMatchDoUsuarioAsync(id);
        if (match is null) return NotFound();

        if (match.DataConclusao != null)
            return Conflict(new { erro = "Essa troca já foi concluída." });
        if (match.Status != "Aceito")
            return Conflict(new { erro = "Esse match não está mais ativo." });
        if (match.LivroA.StatusLivroId != "Disponivel" || match.LivroB.StatusLivroId != "Disponivel")
            return Conflict(new { erro = "Um dos livros não está mais disponível para troca." });

        var souA = match.LeitorAId == LeitorIdAtual;
        if (souA) match.ConfirmouA = true; else match.ConfirmouB = true;

        var outroId = souA ? match.LeitorBId : match.LeitorAId;
        var meuNome = (souA ? match.LeitorA : match.LeitorB).Nome;
        var meuLivro = (souA ? match.LivroA : match.LivroB).Titulo;
        var livroDele = (souA ? match.LivroB : match.LivroA).Titulo;

        if (match.ConfirmouA && match.ConfirmouB)
        {
            match.DataConclusao = DateTime.UtcNow;
            match.LivroA.StatusLivroId = "Indisponivel";
            match.LivroB.StatusLivroId = "Indisponivel";

            // Outros matches que usam esses livros perdem o sentido
            var outros = await _db.Matches
                .Where(x => x.IdMatch != match.IdMatch && x.DataConclusao == null &&
                            (x.LivroAId == match.LivroAId || x.LivroBId == match.LivroAId ||
                             x.LivroAId == match.LivroBId || x.LivroBId == match.LivroBId))
                .ToListAsync();
            foreach (var o in outros) o.Status = "Cancelado";

            // O aviso de "falta você" perde o sentido
            _db.Notificacoes.RemoveRange(await _db.Notificacoes
                .Where(n => n.Tipo == "confirmacao" && n.ReferenciaId == match.IdMatch)
                .ToListAsync());

            _db.Notificar(match.LeitorAId, "concluida", match.IdMatch,
                $"Troca concluída! \"{match.LivroA.Titulo}\" por \"{match.LivroB.Titulo}\".");
            _db.Notificar(match.LeitorBId, "concluida", match.IdMatch,
                $"Troca concluída! \"{match.LivroB.Titulo}\" por \"{match.LivroA.Titulo}\".");
        }
        else
        {
            _db.Notificar(outroId, "confirmacao", match.IdMatch,
                $"{meuNome} confirmou a troca de \"{livroDele}\" por \"{meuLivro}\". Falta você!");
        }

        await _db.SaveChangesAsync();
        return Ok(MapConfirmacao(match));
    }

    [HttpDelete("{id}/confirmar-troca")]
    public async Task<IActionResult> RetirarConfirmacao(int id)
    {
        var match = await CarregarMatchDoUsuarioAsync(id);
        if (match is null) return NotFound();

        if (match.DataConclusao != null)
            return Conflict(new { erro = "Essa troca já foi concluída." });
        if (match.Status != "Aceito")
            return Conflict(new { erro = "Esse match não está mais ativo." });

        var souA = match.LeitorAId == LeitorIdAtual;
        if (souA) match.ConfirmouA = false;
        else match.ConfirmouB = false;

        // O aviso "falta você" que a outra pessoa recebeu deixa de valer
        var outroId = souA ? match.LeitorBId : match.LeitorAId;
        _db.Notificacoes.RemoveRange(await _db.Notificacoes
            .Where(n => n.Tipo == "confirmacao" && n.ReferenciaId == id && n.LeitorId == outroId && !n.Lida)
            .ToListAsync());

        await _db.SaveChangesAsync();
        return Ok(MapConfirmacao(match));
    }

    // ===== Avaliação =====

    [HttpPost("{id}/avaliacao")]
    public async Task<IActionResult> Avaliar(int id, AvaliarRequestDto dto)
    {
        var meuId = LeitorIdAtual;

        var match = await _db.Matches.FirstOrDefaultAsync(m => m.IdMatch == id);
        if (match is null || (match.LeitorAId != meuId && match.LeitorBId != meuId))
            return NotFound();

        if (match.DataConclusao is null)
            return BadRequest(new { erro = "Só é possível avaliar uma troca concluída." });

        if (dto.Nota < 1 || dto.Nota > 5)
            return BadRequest(new { erro = "A nota deve ser de 1 a 5 estrelas." });

        var comentario = string.IsNullOrWhiteSpace(dto.Comentario) ? null : dto.Comentario.Trim();
        if (comentario is { Length: > 300 })
            return BadRequest(new { erro = "O comentário deve ter no máximo 300 caracteres." });

        var avaliadoId = match.LeitorAId == meuId ? match.LeitorBId : match.LeitorAId;

        var jaAvaliou = await _db.Avaliacoes
            .AnyAsync(a => a.MatchId == id && a.AvaliadorId == meuId);

        if (jaAvaliou)
            return Conflict(new { erro = "Você já avaliou esta troca." });

        _db.Avaliacoes.Add(new Avaliacao
        {
            MatchId = id,
            AvaliadorId = meuId,
            AvaliadoId = avaliadoId,
            Nota = dto.Nota,
            Comentario = comentario,
            DataCriacao = DateTime.UtcNow
        });

        var avaliador = await _db.Leitores.FindAsync(meuId);
        _db.Notificar(avaliadoId, "avaliacao", id,
            $"{avaliador?.Nome} avaliou a sua troca com {new string('★', dto.Nota)}.");

        await _db.SaveChangesAsync();
        return NoContent();
    }
}