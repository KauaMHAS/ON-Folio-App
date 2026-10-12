namespace Saori.Api.DTOs
{
    public class ProporEncontroRequestDto
    {
        public int MatchId { get; set; }
        public int PontoTrocaId { get; set; }
        /// <summary>Data e hora com fuso (ex.: 2026-10-20T14:30:00-03:00).</summary>
        public DateTimeOffset DataHora { get; set; }
    }
}
