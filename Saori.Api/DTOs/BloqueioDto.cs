namespace Saori.Api.DTOs
{
    public class BloqueioDto
    {
        public int IdBloqueio { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string? Autor { get; set; }
    }
}
