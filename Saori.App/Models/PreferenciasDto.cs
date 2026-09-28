using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class PreferenciasDto
    {
        public List<string> Generos { get; set; } = new();
        public List<string> Autores { get; set; } = new();
        public List<string> Idiomas { get; set; } = new();
        public string? FaixaEtariaPreferida { get; set; }
        public List<BloqueioDto> Bloqueios { get; set; } = new();
    }

}
