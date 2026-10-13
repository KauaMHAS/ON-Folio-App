using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class PontoTrocaDto
    {
        public int IdPontoTroca { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string? Estado { get; set; }
        public string? HorarioFuncionamento { get; set; }
        public string InstituicaoNome { get; set; } = string.Empty;
        public string? Descricao { get; set; }

        public bool TemDescricao => !string.IsNullOrWhiteSpace(Descricao);
        public bool TemHorario => !string.IsNullOrWhiteSpace(HorarioFuncionamento);
    }

}
