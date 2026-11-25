namespace Saori.Api.DTOs;

/// <summary>Um livro que eu curti no Descobrir.</summary>
public class CurtidoDto
{
    public int IdLivro { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Autor { get; set; }
    public List<string> FotosUrls { get; set; } = new();
    public string DonoNome { get; set; } = string.Empty;

    /// <summary>O meu livro que eu estava oferecendo quando dei o like.</summary>
    public string? LivroOferecidoTitulo { get; set; }

    /// <summary>Já deu match: o like não pode mais ser desfeito.</summary>
    public bool TemMatch { get; set; }

    public DateTime DataAcao { get; set; }
}
