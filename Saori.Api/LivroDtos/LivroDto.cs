using Microsoft.AspNetCore.Http;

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
    }
}
