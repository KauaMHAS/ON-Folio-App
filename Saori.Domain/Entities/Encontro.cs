namespace Saori.Domain.Entities;

public class Encontro
{
    public int IdEncontro { get; set; }

    public int MatchId { get; set; }
    public Match Match { get; set; } = null!;

    public int PontoTrocaId { get; set; }
    public PontoTroca PontoTroca { get; set; } = null!;

    public DateTime DataHora { get; set; }          // sempre em UTC

    public int PropostoPorId { get; set; }
    public Leitor PropostoPor { get; set; } = null!;

    public string Status { get; set; } = "Proposto"; // Proposto | Aceito | Recusado | Cancelado
    public DateTime DataCriacao { get; set; }
    public DateTime? DataResposta { get; set; }
}