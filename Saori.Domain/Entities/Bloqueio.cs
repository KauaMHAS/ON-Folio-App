using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class Bloqueio
    {
        public int IdBloqueio { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string? Autor { get; set; }
        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;
    }
}
