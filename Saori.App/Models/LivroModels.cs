using System.Text.Json.Serialization;
using Microsoft.Maui.Controls;

namespace Saori.App.Models;

public class LivroDto
{
    public int IdLivro { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Autor { get; set; } = string.Empty;
    public string Genero { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string StatusLivroId { get; set; } = string.Empty;

    public List<string> FotosUrls { get; set; } = new();

    public static List<string> GenerosDisponiveis { get; } = new()
    {
        "Romance",
        "Ficção Científica",
        "Fantasia",
        "Terror",
        "Suspense",
        "Drama",
        "Biografia",
        "Autoajuda",
        "Infantil",
        "Juvenil",
        "Didático/Acadêmico",
        "Poesia",
        "Quadrinhos/HQ",
        "Outro"
    };

    // Imagem baixada pelo LivroService (não vem do JSON da API).
    [JsonIgnore] public ImageSource? FotoCapa { get; set; }
    [JsonIgnore] public bool TemFoto => FotoCapa is not null;
    [JsonIgnore] public bool SemFoto => FotoCapa is null;
    [JsonIgnore] public string AutorMaiusculo => Autor.ToUpperInvariant();
}