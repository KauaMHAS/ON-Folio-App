namespace Saori.Api.DTOs
{
    public class LoginResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public LeitorDto Leitor { get; set; } = null!;
    }
}
