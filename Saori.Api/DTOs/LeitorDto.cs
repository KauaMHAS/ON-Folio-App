namespace Saori.Api.DTOs
{
    public class LeitorDto
    {
        public int IdLeitor { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string? FotoUrl { get; set; }

        public string? BannerUrl { get; set; }

    }


}
