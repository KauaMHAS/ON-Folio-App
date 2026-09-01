using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models.TrocaModels
{
    public class TrocaDto
    {
        public int IdTroca { get; set; }
        public string Status { get; set; } = string.Empty;
        public string OutroLeitorNome { get; set; } = string.Empty;
        public bool SouOReceptor { get; set; }
        public string MeuLivro { get; set; } = string.Empty;
        public string LivroDoOutro { get; set; } = string.Empty;
        public string? PontoTrocaNome { get; set; }
        public DateTime? DataRetirada { get; set; }
        public DateTime? DataEntrega { get; set; }
    }
}
