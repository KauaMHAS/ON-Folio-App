namespace Saori.Api.DTOs
{
    public class AdicionarInteresseRequestDto
    {
        public string Titulo { get; set; } = string.Empty;
        public string? Autor { get; set; }
        public string? Genero { get; set; }
    }
}
