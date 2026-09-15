using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class MatchDto
    {
        public int IdMatch { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime DataCriacao { get; set; }
        public int OutroLeitorId { get; set; }
        public string OutroLeitorNome { get; set; } = string.Empty;
        public string? OutroLeitorFotoUrl { get; set; }
        public string LivroQueEuOfereco { get; set; } = string.Empty;
        public string LivroQueEuGanho { get; set; } = string.Empty;
        public string? CapaLivroQueEuGanho { get; set; }
        public bool TemMensagens { get; set; }
        public string TempoRelativo { get; set; } = string.Empty;

        public string Subtitulo => $"Tem interesse em {LivroQueEuOfereco}";
    }

}
