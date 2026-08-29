using System.Collections.Generic;
using System.Numerics;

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

        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;

        // Uma Troca pode envolver vários Livros ao mesmo tempo
        public ICollection<Livro> Livros { get; set; } = new List<Livro>();
    }
}