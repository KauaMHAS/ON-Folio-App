namespace Saori.Api.DTOs
{
    public class CadastroRequestDto
    {
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
        public string? Cidade { get; set; }
    }
}
