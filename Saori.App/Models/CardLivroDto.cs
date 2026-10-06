using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;


namespace Saori.App.Models
{
   
    public class CardLivroDto
    {
        public int IdLivro { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Autor { get; set; } = string.Empty;
        public string Genero { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public List<string> FotosUrls { get; set; } = new();
        public int DonoId { get; set; }
        public string DonoNome { get; set; } = string.Empty;
        public bool EstaNaMinhaWishlist { get; set; }

        // Imagens baixadas pelo app (não vêm do JSON)
        [JsonIgnore] public List<ImageSource> Imagens { get; set; } = new();

        [JsonIgnore] public ImageSource? Capa { get; set; }

        [JsonIgnore] public bool SemFotos => FotosUrls.Count == 0;
        [JsonIgnore] public bool FalhouImagens => FotosUrls.Count > 0 && Imagens.Count == 0;
    }
}
