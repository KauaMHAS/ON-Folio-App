namespace Saori.Api.DTOs
{
    public class PontoParceiroDto
    {
        public int IdPonto { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string? HorarioFuncionamento { get; set; }
        public string? FotoUrl { get; set; }
    }
}
