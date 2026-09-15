using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class CurtirResponse
    {
        public bool DeuMatch { get; set; }
        public int? IdMatch { get; set; }
        public string? OutroLeitorNome { get; set; }
        public string? MeuLivroTitulo { get; set; }
        public string? LivroDeleTitulo { get; set; }
        public string? MinhaFotoLivroUrl { get; set; }
        public string? FotoLivroDeleUrl { get; set; }
    }
}
