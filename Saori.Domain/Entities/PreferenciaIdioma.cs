using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class PreferenciaIdioma
    {
        public int IdPreferenciaIdioma { get; set; }
        public string Idioma { get; set; } = string.Empty;
        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;
    }
}
