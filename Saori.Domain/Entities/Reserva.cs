using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class Reserva
    {
        public int IdReserva { get; set; }
        public DateTime DataReserva { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = string.Empty;

        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;

        public int PontoTrocaId { get; set; }
        public PontoTroca PontoTroca { get; set; } = null!;
    }
}
