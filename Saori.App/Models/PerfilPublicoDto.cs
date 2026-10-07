using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;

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

        public double? MediaAvaliacao { get; set; }
        public int TotalAvaliacoes { get; set; }

        [JsonIgnore]
        public string TextoAvaliacao => MediaAvaliacao is double m
            ? $"★ {m.ToString("0.0", CultureInfo.GetCultureInfo("pt-BR"))} · {TotalAvaliacoes} {(TotalAvaliacoes == 1 ? "avaliação" : "avaliações")}"
            : "Sem avaliações ainda";

        public string IdadeTexto => Idade is null ? "" : $"{Idade} anos";
    }
}
