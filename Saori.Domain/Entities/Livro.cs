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

        public string? Idioma { get; set; }
        public string? FaixaEtaria { get; set; }

        public ICollection<FotoLivro> Fotos { get; set; } = new List<FotoLivro>(); // ← trocou FotoUrl por isso

        public int ListaDesejosId { get; set; }
        public ListaDesejos ListaDesejos { get; set; } = null!;

        public string StatusLivroId { get; set; } = string.Empty;
        public StatusLivro StatusLivro { get; set; } = null!;

        public int? TrocaId { get; set; }
        public Troca? Troca { get; set; }

        public int? PontoTrocaId { get; set; }
        public PontoTroca? PontoTroca { get; set; }

        public string? Descricao { get; set; }

        public bool Ofertado { get; set; }
    }
}