using System.Collections.Generic;

namespace Saori.Domain.Entities
{
    public class Livro
    {
        public int IdLivro { get; set; }
        public string Status { get; set; } = string.Empty; // campo legado, sem uso funcional
        public string Estado { get; set; } = string.Empty; // estado de conservação
        public string Titulo { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public string Edicao { get; set; } = string.Empty;
        public string Genero { get; set; } = string.Empty;
        public string? FotoUrl { get; set; } // ← novo

        public int ListaDesejosId { get; set; }
        public ListaDesejos ListaDesejos { get; set; } = null!;

        public string StatusLivroId { get; set; } = string.Empty; // disponibilidade
        public StatusLivro StatusLivro { get; set; } = null!;

        public int? TrocaId { get; set; }
        public Troca? Troca { get; set; }
    }
}