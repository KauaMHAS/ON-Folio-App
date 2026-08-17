using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class Instituicao
    {
        public int IdInstituicao { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Telefone { get; set; }
        public string? HorarioFuncionamento { get; set; }
        public string Endereco { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty; // ex: "Escola", "Biblioteca"

        public ICollection<PontoTroca> PontosTroca { get; set; } = new List<PontoTroca>();
    }
}