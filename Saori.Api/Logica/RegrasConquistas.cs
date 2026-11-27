namespace Saori.Api.Logica;

/// <summary>Números do leitor usados para calcular as conquistas.</summary>
public record EstatisticasLeitor(
    int LivrosCadastrados,
    int TrocasConcluidas,
    int Matches,
    double? MediaAvaliacao,
    int TotalAvaliacoes,
    int GenerosRecebidos,
    int EncontrosEmBiblioteca,
    int LivrosNaListaDeDesejos);

public class Conquista
{
    public string Chave { get; init; } = string.Empty;
    public string Icone { get; init; } = string.Empty;
    public string Titulo { get; init; } = string.Empty;
    public string Descricao { get; init; } = string.Empty;
    public int Atual { get; init; }
    public int Meta { get; init; }
    public bool Conquistada { get; init; }
}

/// <summary>
/// Conquistas calculadas a partir do que o leitor já fez (sem tabela no banco).
/// Para criar uma nova, é só acrescentar uma linha em Calcular.
/// </summary>
public static class RegrasConquistas
{
    public const double MediaBemAvaliado = 4.5;
    public const int AvaliacoesBemAvaliado = 3;

    public static List<Conquista> Calcular(EstatisticasLeitor e)
    {
        var bemAvaliado = e.TotalAvaliacoes >= AvaliacoesBemAvaliado
                          && (e.MediaAvaliacao ?? 0) >= MediaBemAvaliado;

        return new List<Conquista>
        {
            Por("primeiro-livro", "📚", "Primeiro livro", "Cadastrou um livro para troca", e.LivrosCadastrados, 1),
            Por("primeiro-match", "💬", "Primeiro match", "Deu match com outro leitor", e.Matches, 1),
            Por("primeira-troca", "🤝", "Primeira troca", "Concluiu a primeira troca", e.TrocasConcluidas, 1),
            Por("cinco-trocas", "🔁", "Trocador", "Concluiu 5 trocas", e.TrocasConcluidas, 5),
            Por("dez-trocas", "🏆", "Mestre das trocas", "Concluiu 10 trocas", e.TrocasConcluidas, 10),
            Por("explorador", "🧭", "Explorador", "Recebeu livros de 3 gêneros diferentes", e.GenerosRecebidos, 3),
            Por("biblioteca", "📍", "Encontro na biblioteca", "Fez uma troca em um ponto parceiro", e.EncontrosEmBiblioteca, 1),
            Por("sonhador", "⭐", "Sonhador", "Tem 5 livros na lista de desejos", e.LivrosNaListaDeDesejos, 5),
            new Conquista
            {
                Chave = "bem-avaliado",
                Icone = "🌟",
                Titulo = "Bem avaliado",
                Descricao = $"Média {MediaBemAvaliado:0.0} ou mais em pelo menos {AvaliacoesBemAvaliado} avaliações",
                Atual = Math.Min(e.TotalAvaliacoes, AvaliacoesBemAvaliado),
                Meta = AvaliacoesBemAvaliado,
                Conquistada = bemAvaliado
            }
        };
    }

    private static Conquista Por(string chave, string icone, string titulo, string descricao, int atual, int meta) => new()
    {
        Chave = chave,
        Icone = icone,
        Titulo = titulo,
        Descricao = descricao,
        Atual = Math.Clamp(atual, 0, meta),
        Meta = meta,
        Conquistada = atual >= meta
    };
}
