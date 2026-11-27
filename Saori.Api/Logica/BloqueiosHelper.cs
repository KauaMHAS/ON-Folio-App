using Microsoft.EntityFrameworkCore;
using Saori.Infrastructure.Data;

namespace Saori.Api;

/// <summary>Consultas de bloqueio usadas por vários controllers.</summary>
public static class BloqueiosHelper
{
    /// <summary>Ids de quem eu bloqueei e de quem me bloqueou (os dois lados somem um para o outro).</summary>
    public static async Task<HashSet<int>> IdsBloqueadosEntreAsync(this SaoriDbContext db, int meuId)
    {
        var ids = await db.BloqueiosUsuario
            .Where(b => b.BloqueadorId == meuId || b.BloqueadoId == meuId)
            .Select(b => b.BloqueadorId == meuId ? b.BloqueadoId : b.BloqueadorId)
            .ToListAsync();
        return ids.ToHashSet();
    }

    /// <summary>true se qualquer um dos dois bloqueou o outro.</summary>
    public static Task<bool> HaBloqueioEntreAsync(this SaoriDbContext db, int a, int b) =>
        db.BloqueiosUsuario.AnyAsync(x =>
            (x.BloqueadorId == a && x.BloqueadoId == b) ||
            (x.BloqueadorId == b && x.BloqueadoId == a));
}
