using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class Troca
    {
        public int IdTroca { get; set; }
        public int PontosGerados { get; set; }
        public DateTime? DataRetirada { get; set; }
        public DateTime? DataEntrega { get; set; }

        public int IdStatusTroca { get; set; }
        public StatusTroca StatusTroca { get; set; } = null!;

        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;

        public int LivroId { get; set; }
        public Livro Livro { get; set; } = null!;
    }
}
