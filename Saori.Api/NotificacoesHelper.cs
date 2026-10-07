using Microsoft.EntityFrameworkCore;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api;

public static class NotificacoesHelper
{
    public static void Notificar(this SaoriDbContext db, int leitorId, string tipo, int? referenciaId, string mensagem) =>
        db.Notificacoes.Add(new Notificacao
        {
            LeitorId = leitorId,
            Tipo = tipo,
            ReferenciaId = referenciaId,
            Mensagem = mensagem,
            DataEnvio = DateTime.UtcNow,
            Lida = false,
            Quantidade = 1
        });

    /// <summary>Mensagens do mesmo chat viram uma única notificação não lida.</summary>
    public static async Task NotificarMensagemAsync(
        this SaoriDbContext db, int destinatarioId, string remetenteNome, int matchId)
    {
        var existente = await db.Notificacoes.FirstOrDefaultAsync(n =>
            n.LeitorId == destinatarioId && n.Tipo == "mensagem" &&
            n.ReferenciaId == matchId && !n.Lida);

        if (existente is null)
        {
            db.Notificar(destinatarioId, "mensagem", matchId, $"{remetenteNome} enviou uma mensagem");
            return;
        }

        existente.Quantidade++;
        existente.DataEnvio = DateTime.UtcNow;
        existente.Mensagem = $"{remetenteNome}: {existente.Quantidade} novas mensagens";
    }
}