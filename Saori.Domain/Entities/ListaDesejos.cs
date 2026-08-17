using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class ListaDesejos
    {
        public int Id { get; set; }
        public DateTime DataCriacao { get; set; } = DateTime.UtcNow;

        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;

        public ICollection<Livro> Livros { get; set; } = new List<Livro>();
    }
}
