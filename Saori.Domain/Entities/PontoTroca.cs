using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class PontoTroca
    {
        public int IdTroca { get; set; } // PK — nome mantido conforme confirmado (não é typo)
        public decimal? Longitude { get; set; } // ← trocado de double para decimal
        public decimal? Latitude { get; set; }  // ← trocado de double para decimal
        public string? HorarioFuncionamento { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;

        public int InstituicaoId { get; set; }
        public Instituicao Instituicao { get; set; } = null!;

        public string? Descricao { get; set; }

        public string? Estado { get; set; }   // UF, ex.: "SP"

        public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
        public ICollection<Livro> LivrosArmazenados { get; set; } = new List<Livro>();

        public bool Ativo { get; set; } = true;
        public string Origem { get; set; } = "Sugerida";   // Sugerida | Parceira
        public string? FotoUrl { get; set; }
        public string? Telefone { get; set; }
    }
}
