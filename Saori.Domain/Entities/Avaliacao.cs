using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities;

public class Avaliacao
{
    public int IdAvaliacao { get; set; }
    public int MatchId { get; set; }
    public int AvaliadorId { get; set; }
    public int AvaliadoId { get; set; }
    public int Nota { get; set; }
    public string? Comentario { get; set; }
    public DateTime DataCriacao { get; set; }
}