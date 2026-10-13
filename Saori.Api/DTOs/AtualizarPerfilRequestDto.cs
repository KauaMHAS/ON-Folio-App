namespace Saori.Api.DTOs
{
    public class AtualizarPerfilRequestDto
    {
        public string Nome { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string? Estado { get; set; }   // NOVO
    }
}
