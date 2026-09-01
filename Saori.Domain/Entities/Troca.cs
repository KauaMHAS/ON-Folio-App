using System.Collections.Generic;

namespace Saori.Domain.Entities
{
    public class Troca
    {
        public int IdTroca { get; set; }
        public int? PontosGerados { get; set; }
        public DateTime? DataRetirada { get; set; }
        public DateTime? DataEntrega { get; set; }

        public int IdStatusTroca { get; set; }
        public StatusTroca StatusTroca { get; set; } = null!;

        public int LeitorId { get; set; } // quem solicitou a troca
        public Leitor Leitor { get; set; } = null!;

        public int? LeitorReceptorId { get; set; } // quem precisa aceitar/recusar
        public Leitor? LeitorReceptor { get; set; }

        public int? PontoTrocaId { get; set; } // onde vai acontecer o encontro
        public PontoTroca? PontoTroca { get; set; }

        public ICollection<Livro> Livros { get; set; } = new List<Livro>();
    }
}