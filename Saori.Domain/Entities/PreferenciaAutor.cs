using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class PreferenciaAutor
    {
        public int IdPreferenciaAutor { get; set; }
        public string Autor { get; set; } = string.Empty;
        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;
    }
}
