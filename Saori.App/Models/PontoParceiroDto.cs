using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class PontoParceiroDto
    {
        public int IdPonto { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string? HorarioFuncionamento { get; set; }
        public string? FotoUrl { get; set; }

        public string TextoHorario =>
            string.IsNullOrWhiteSpace(HorarioFuncionamento) ? "Horário não informado" : HorarioFuncionamento!;
    }
}
