using Microsoft.AspNetCore.Http;

namespace Saori.Api.LivroDtos
{
    public class CadastrarLivroRequestDto
    {
        public string Titulo { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public string? Genero { get; set; }
        public string? Estado { get; set; }
        public string? Idioma { get; set; }
        public string? FaixaEtaria { get; set; }
        public List<IFormFile>? Fotos { get; set; } // ← agora é uma lista
    }
}
