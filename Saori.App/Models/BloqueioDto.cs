using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class BloqueioDto
    {
        public int IdBloqueio { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string? Autor { get; set; }
    }
}
