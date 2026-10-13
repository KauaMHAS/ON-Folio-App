namespace Saori.Api;

public static class Estados
{
    public static readonly string[] Siglas =
    {
        "AC","AL","AP","AM","BA","CE","DF","ES","GO","MA","MT","MS","MG","PA",
        "PB","PR","PE","PI","RJ","RN","RS","RO","RR","SC","SP","SE","TO"
    };

    // Devolve a sigla em maiúsculas, ou null se vazia/inválida
    public static string? Normalizar(string? valor)
    {
        var uf = valor?.Trim().ToUpperInvariant();
        return uf is { Length: 2 } && Siglas.Contains(uf) ? uf : null;
    }
}
