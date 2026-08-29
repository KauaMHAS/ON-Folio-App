using System.Collections.Generic;

namespace Saori.Domain.Entities
{
    public class Livro
    {
        public int IdLivro { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public string Edicao { get; set; } = string.Empty;
        public string Genero { get; set; } = string.Empty;

        // Todo livro pertence a exatamente 1 ListaDesejos (que, por sua vez, pertence a 1 Leitor)
        public int ListaDesejosId { get; set; }
        public ListaDesejos ListaDesejos { get; set; } = null!;

        // Todo livro tem exatamente 1 StatusLivro
        public string StatusLivroId { get; set; } = string.Empty;
        public StatusLivro StatusLivro { get; set; } = null!;

        // Um livro PODE estar associado a 0 ou 1 Troca no momento
        public int? TrocaId { get; set; }
        public Troca? Troca { get; set; }
    }
}