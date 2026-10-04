namespace Saori.Api;

public static class Presenca
{
    public static readonly TimeSpan JanelaOnline = TimeSpan.FromMinutes(2);

    public static bool EstaOnline(DateTime? ultimoAcesso) =>
        ultimoAcesso is not null && DateTime.UtcNow - ultimoAcesso.Value <= JanelaOnline;

    public static string Texto(DateTime? ultimoAcesso)
    {
        if (ultimoAcesso is null) return "Offline";

        var diff = DateTime.UtcNow - ultimoAcesso.Value;
        if (diff <= JanelaOnline) return "Online";
        if (diff.TotalMinutes < 60) return $"Visto há {(int)diff.TotalMinutes} min";
        if (diff.TotalHours < 24) return $"Visto há {(int)diff.TotalHours} h";
        if (diff.TotalDays < 7) return $"Visto há {(int)diff.TotalDays} d";
        return "Offline";
    }
}