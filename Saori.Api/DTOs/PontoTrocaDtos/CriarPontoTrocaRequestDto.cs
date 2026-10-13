namespace Saori.Api.DTOs.PontoTrocaDtos
{
    public class CriarPontoTrocaRequestDto
    {
        public string Nome { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;

        public string? Estado { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string? HorarioFuncionamento { get; set; }
        public int InstituicaoId { get; set; }
    }

}
