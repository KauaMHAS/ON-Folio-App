using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Saori.Domain.Entities;

namespace Saori.Api.Push;

/// <summary>
/// "Ouve" o banco: toda notificação criada (ou atualizada, como as mensagens agrupadas)
/// vira um push no celular. Assim nenhum controller precisa mudar.
/// </summary>
public class NotificacaoPushInterceptor : SaveChangesInterceptor
{
    private readonly FilaPush _fila;

    // Guarda, para cada DbContext, as notificações vistas antes do SaveChanges
    private readonly ConditionalWeakTable<DbContext, List<Notificacao>> _pendentes = new();

    public NotificacaoPushInterceptor(FilaPush fila) => _fila = fila;

    private void Capturar(DbContext? db)
    {
        if (db is null) return;

        var lista = db.ChangeTracker.Entries<Notificacao>()
            .Where(e => e.State == EntityState.Added
                        || (e.State == EntityState.Modified
                            && e.Property(n => n.Mensagem).IsModified
                            && !e.Entity.Lida))
            .Select(e => e.Entity)
            .ToList();

        _pendentes.Remove(db);
        if (lista.Count > 0) _pendentes.Add(db, lista);
    }

    private void Enviar(DbContext? db)
    {
        if (db is null || !_pendentes.TryGetValue(db, out var lista)) return;
        _pendentes.Remove(db);

        foreach (var n in lista)
            _fila.Enfileirar(new ItemPush(n.IdNotificacao, n.LeitorId, n.Tipo, n.ReferenciaId, n.Mensagem));
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Capturar(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Capturar(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        Enviar(eventData.Context);
        return base.SavedChanges(eventData, result);
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Enviar(eventData.Context);
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    // Se o SaveChanges falhar, nada é enviado
    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        if (eventData.Context is not null) _pendentes.Remove(eventData.Context);
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null) _pendentes.Remove(eventData.Context);
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }
}
