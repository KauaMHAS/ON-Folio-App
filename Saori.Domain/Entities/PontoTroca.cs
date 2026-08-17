using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class PontoTroca
    {
        public int IdTroca { get; set; } // PK — nome mantido conforme confirmado (não é typo)
        public double? Longitude { get; set; }
        public double? Latitude { get; set; }
        public string? HorarioFuncionamento { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;

        public int InstituicaoId { get; set; }
        public Instituicao Instituicao { get; set; } = null!;

        public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
    }
}
