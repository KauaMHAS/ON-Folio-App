using System.Text.Json.Serialization;

namespace Saori.App.Models;

/// <summary>Um livro que eu curti no Descobrir (vem de GET api/descobrir/curtidos).</summary>
public class CurtidoDto
{
    public int IdLivro { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Autor { get; set; }
    public List<string> FotosUrls { get; set; } = new();
    public string DonoNome { get; set; } = string.Empty;
    public string? LivroOferecidoTitulo { get; set; }
    public bool TemMatch { get; set; }
    public DateTime DataAcao { get; set; }

    // Preenchido pelo app (não vem do JSON)
    [JsonIgnore] public ImageSource? Capa { get; set; }

    [JsonIgnore] public bool PodeDesfazer => !TemMatch;
    [JsonIgnore] public bool TemLivroOferecido => !string.IsNullOrWhiteSpace(LivroOferecidoTitulo);
}
