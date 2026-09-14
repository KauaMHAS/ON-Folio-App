using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class FotoLivro
    {
        public int IdFoto { get; set; }
        public string Url { get; set; } = string.Empty;
        public int Ordem { get; set; }

        public int LivroId { get; set; }
        public Livro Livro { get; set; } = null!;
    }
}