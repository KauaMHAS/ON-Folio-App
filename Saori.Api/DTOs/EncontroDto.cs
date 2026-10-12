namespace Saori.Api.DTOs
{
    public class EncontroDto
    {
        public int IdEncontro { get; set; }
        public int MatchId { get; set; }
        public int PontoTrocaId { get; set; }
        public string PontoNome { get; set; } = string.Empty;
        public string PontoEndereco { get; set; } = string.Empty;
        public string? PontoHorario { get; set; }
        public DateTime DataHora { get; set; }           // UTC
        public string Status { get; set; } = string.Empty;
        public bool PropostoPorMim { get; set; }
        public string PropostoPorNome { get; set; } = string.Empty;
    }
}
