namespace Saori.Domain.Entities
{
    public class Interesse
    {
        public int IdInteresse { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string? Autor { get; set; }
        public string? Genero { get; set; }
        public DateTime DataAdicionado { get; set; } = DateTime.UtcNow;

        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;
    }
}