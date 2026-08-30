using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class InteresseDto
    {
        public int IdInteresse { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string? Autor { get; set; }
        public string? Genero { get; set; }
        public DateTime DataAdicionado { get; set; }
    }
}
