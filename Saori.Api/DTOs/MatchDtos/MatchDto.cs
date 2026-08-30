namespace Saori.Api.DTOs.MatchDtos
{
    public class MatchDto
    {
        public int IdMatch { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime DataCriacao { get; set; }
        public string OutroLeitorNome { get; set; } = string.Empty;
        public string LivroQueEuOfereco { get; set; } = string.Empty; // meu livro envolvido
        public string LivroQueEuGanho { get; set; } = string.Empty;   // livro do outro que eu quero
    }

}
