using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models.PontoTrocaModels
{
    public class LivroResumoDto
    {
        public int IdLivro { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public string? FotoUrl { get; set; }
    }
}
