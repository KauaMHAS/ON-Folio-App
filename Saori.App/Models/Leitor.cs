using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class Leitor
    {
        public int IdLeitor { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int Pontos { get; set; }

        public string? Bio { get; set; }        // ← adicione
        public string? FotoUrl { get; set; }    // ← adicione

        public string? BannerUrl { get; set; }
    }

}
