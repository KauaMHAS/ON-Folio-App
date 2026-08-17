using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    // PK textual, conforme o DER (ex: "Disponivel", "Reservado", "Indisponivel")
    public class StatusLivro
    {
        public string StatusLivroId { get; set; } = string.Empty;

        public ICollection<Livro> Livros { get; set; } = new List<Livro>();
    }
}