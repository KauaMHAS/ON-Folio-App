namespace Saori.Api.DTOs.PontoTrocaDtos
{
    public class PontoTrocaDto
    {
        public int IdPontoTroca { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;

        public string? Estado { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string? HorarioFuncionamento { get; set; }
        public string InstituicaoNome { get; set; } = string.Empty;

        public string? Descricao { get; set; }

        public string Origem { get; set; } = "Sugerida";
        public string? FotoUrl { get; set; }
    }
}
