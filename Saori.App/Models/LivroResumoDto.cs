using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Saori.App.Models
{
    public class LivroResumoDto
    {
        public int IdLivro { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public string? FotoUrl { get; set; }

        [JsonIgnore] public ImageSource? Capa { get; set; }
    }
}
