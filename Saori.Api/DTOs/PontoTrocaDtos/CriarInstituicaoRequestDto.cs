namespace Saori.Api.DTOs.PontoTrocaDtos
{
    public class CriarInstituicaoRequestDto
    {
        public string Nome { get; set; } = string.Empty;
        public string? Telefone { get; set; }
        public string? HorarioFuncionamento { get; set; }
        public string Endereco { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty; // "Escola", "Biblioteca", "Outro"
    }
}
