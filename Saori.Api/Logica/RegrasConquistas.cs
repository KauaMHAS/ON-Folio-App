


namespace Saori.Api.Logica;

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
            Por("primeiro-livro", "📚", "Primeiro livro", "Cadastre um livro para troca", "Cadastrou um livro para troca", e.LivrosCadastrados, 1),
            Por("primeiro-match", "💬", "Primeiro match", "Dê match com outro leitor", "Deu match com outro leitor", e.Matches, 1),
            Por("primeira-troca", "🤝", "Primeira troca", "Conclua sua primeira troca", "Concluiu a primeira troca", e.TrocasConcluidas, 1),
            Por("cinco-trocas", "🔁", "Trocador", "Conclua 5 trocas", "Concluiu 5 trocas", e.TrocasConcluidas, 5),
            Por("dez-trocas", "🏆", "Mestre das trocas", "Conclua 10 trocas", "Concluiu 10 trocas", e.TrocasConcluidas, 10),
            Por("explorador", "🧭", "Explorador", "Receba livros de 3 gêneros diferentes", "Recebeu livros de 3 gêneros diferentes", e.GenerosRecebidos, 3),
            Por("biblioteca", "📍", "Encontro na biblioteca", "Faça uma troca em um ponto parceiro", "Fez uma troca em um ponto parceiro", e.EncontrosEmBiblioteca, 1),
            Por("sonhador", "⭐", "Sonhador", "Adicione 5 livros à sua lista de desejos", "Adicionou 5 livros à lista de desejos", e.LivrosNaListaDeDesejos, 5),
            new Conquista
            {
                Chave = "bem-avaliado",
                Icone = "🌟",
                Titulo = "Bem avaliado",
                Descricao = bemAvaliado
                    ? $"Conseguiu média {MediaBemAvaliado:0.0} ou mais em pelo menos {AvaliacoesBemAvaliado} avaliações"
                    : $"Consiga média {MediaBemAvaliado:0.0} ou mais em pelo menos {AvaliacoesBemAvaliado} avaliações",
                Atual = Math.Min(e.TotalAvaliacoes, AvaliacoesBemAvaliado),
                Meta = AvaliacoesBemAvaliado,
                Conquistada = bemAvaliado
            }
        };
    }

    private static Conquista Por(
        string chave,
        string icone,
        string titulo,
        string descricaoPendente,
        string descricaoConcluida,
        int atual,
        int meta)
    {
        var conquistada = atual >= meta;

        return new Conquista
        {
            Chave = chave,
            Icone = icone,
            Titulo = titulo,
            Descricao = conquistada ? descricaoConcluida : descricaoPendente,
            Atual = Math.Clamp(atual, 0, meta),
            Meta = meta,
            Conquistada = conquistada
        };
    }
}

