using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class Livro
    {
        public int IdLivro { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public string? Edicao { get; set; }
        public string? Genero { get; set; }
        public string Estado { get; set; } = string.Empty; // condição física (novo/usado etc.)

        public string StatusLivroId { get; set; } = string.Empty;
        public StatusLivro StatusLivro { get; set; } = null!;

        public int? ListaDesejosId { get; set; }
        public ListaDesejos? ListaDesejos { get; set; }

        // Dono do livro — não estava explícito no DER, adicionado por necessidade funcional
        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;

        public ICollection<Troca> Trocas { get; set; } = new List<Troca>();
    }
}