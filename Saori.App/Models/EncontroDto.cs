using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Saori.App.Models
{
    public class EncontroDto
    {
        public int IdEncontro { get; set; }
        public int MatchId { get; set; }
        public int PontoTrocaId { get; set; }
        public string PontoNome { get; set; } = string.Empty;
        public string PontoEndereco { get; set; } = string.Empty;
        public string? PontoHorario { get; set; }
        public DateTime DataHora { get; set; }            // vem em UTC
        public string Status { get; set; } = string.Empty; // Proposto | Aceito | Recusado | Cancelado
        public bool PropostoPorMim { get; set; }
        public string PropostoPorNome { get; set; } = string.Empty;

        public string QuandoFormatado =>
            DataHora.ToLocalTime().ToString("dd/MM 'às' HH:mm", CultureInfo.InvariantCulture);
    }
}
