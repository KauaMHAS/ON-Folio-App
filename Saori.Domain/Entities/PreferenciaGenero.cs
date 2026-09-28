using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class PreferenciaGenero
    {
        public int IdPreferenciaGenero { get; set; }
        public string Genero { get; set; } = string.Empty;
        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;
    }
}


