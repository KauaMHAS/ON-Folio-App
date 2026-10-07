using Microsoft.AspNetCore.Http;
using System.Text.Json.Serialization;

namespace Saori.Api.LivroDtos
{
    public class LivroDto
    {
        public int IdLivro { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public string Genero { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Idioma { get; set; }
        public string? FaixaEtaria { get; set; }
        public string StatusLivroId { get; set; } = string.Empty;
        public List<string> FotosUrls { get; set; } = new(); // ← agora é uma lista

        public string Situacao { get; set; } = "Disponivel"; // Disponivel | EmTroca | Trocado
        public string? TrocandoCom { get; set; }

        // dentro de LivroDto:
        public List<int> FotosIds { get; set; } = new();

        public class AtualizarLivroRequestDto
        {
            public string Titulo { get; set; } = string.Empty;
            public string Autor { get; set; } = string.Empty;
            public string? Genero { get; set; }
            public string? Estado { get; set; }
        }





    }
}
