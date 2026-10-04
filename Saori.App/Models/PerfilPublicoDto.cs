using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class PerfilPublicoDto
    {
        public int IdLeitor { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string? FotoUrl { get; set; }
        public int? Idade { get; set; }
        public int Pontos { get; set; }

        public string? BannerUrl { get; set; }
        public bool Online { get; set; }
        public string StatusPresenca { get; set; } = "Offline";
        public List<LivroResumoDto> LivrosQuePossui { get; set; } = new();
        public List<InteresseResumoDto> LivrosQueProcura { get; set; } = new();

        public string IdadeTexto => Idade is null ? "" : $"{Idade} anos";
    }
}
