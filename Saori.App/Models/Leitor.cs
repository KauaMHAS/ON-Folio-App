using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;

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

        public string? Estado { get; set; }

        public string? BannerUrl { get; set; }

        public double? MediaAvaliacao { get; set; }
        public int TotalAvaliacoes { get; set; }

        [JsonIgnore]
        public string TextoAvaliacao => MediaAvaliacao is double m
            ? $"★ {m.ToString("0.0", CultureInfo.GetCultureInfo("pt-BR"))} · {TotalAvaliacoes} {(TotalAvaliacoes == 1 ? "avaliação" : "avaliações")}"
            : "Sem avaliações ainda";
    }

}
