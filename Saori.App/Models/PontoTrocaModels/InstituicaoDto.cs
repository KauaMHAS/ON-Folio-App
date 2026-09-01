using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models.PontoTrocaModels
{
    public class InstituicaoDto
    {
        public int IdInstituicao { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Telefone { get; set; }
        public string? HorarioFuncionamento { get; set; }
        public string Endereco { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
    }
}
