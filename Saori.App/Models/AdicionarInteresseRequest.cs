using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class AdicionarInteresseRequest
    {
        public string Titulo { get; set; } = string.Empty;
        public string? Autor { get; set; }
        public string? Genero { get; set; }
    }
}
