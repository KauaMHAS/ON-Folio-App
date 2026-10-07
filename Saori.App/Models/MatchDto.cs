using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Saori.App.Models
{
    public class MatchDto
    {
        public int IdMatch { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime DataCriacao { get; set; }
        public int OutroLeitorId { get; set; }
        public string OutroLeitorNome { get; set; } = string.Empty;
        public string? OutroLeitorFotoUrl { get; set; }
        public string LivroQueEuOfereco { get; set; } = string.Empty;
        public string LivroQueEuGanho { get; set; } = string.Empty;
        public string AutorLivroQueEuOfereco { get; set; } = string.Empty;
        public string AutorLivroQueEuGanho { get; set; } = string.Empty;
        public string? CapaLivroQueEuGanho { get; set; }
        public string? CapaLivroQueEuOfereco { get; set; }
        public bool TemMensagens { get; set; }
        public string TempoRelativo { get; set; } = string.Empty;
        public bool Concluida { get; set; }
        public DateTime? DataConclusao { get; set; }
        public bool ConfirmouEu { get; set; }
        public bool ConfirmouOutro { get; set; }

        // Imagens baixadas pelo app (não vêm do JSON)
        [JsonIgnore] public ImageSource? OutroLeitorFoto { get; set; }
        [JsonIgnore] public ImageSource? CapaLivro { get; set; }
        [JsonIgnore] public ImageSource? CapaMeuLivro { get; set; }

        public int? MinhaNota { get; set; }
        public string? MeuComentario { get; set; }

        [JsonIgnore]
        public string TextoAvaliacao => MinhaNota is int n
            ? new string('★', n) + new string('☆', 5 - n)
            : "☆ Toque para avaliar";

        public string Subtitulo => $"Tem interesse em {LivroQueEuOfereco}";
        public string SubtituloFinalizada => $"{LivroQueEuOfereco} ↔ {LivroQueEuGanho}";

        public string ConcluidaTexto => DataConclusao is null
            ? string.Empty
            : $"✓ Concluída em {DataConclusao.Value.ToLocalTime():dd/MM/yyyy}";

        public string StatusConfirmacao =>
            ConfirmouOutro && !ConfirmouEu ? $"✓ {OutroLeitorNome} confirmou a troca. Falta você!" :
            ConfirmouEu && !ConfirmouOutro ? $"⏳ Aguardando {OutroLeitorNome} confirmar" :
            string.Empty;

        public bool TemStatusConfirmacao => !Concluida && StatusConfirmacao.Length > 0;
    }

    public class ConfirmacaoTrocaDto
    {
        public int IdMatch { get; set; }
        public bool Concluida { get; set; }
        public bool ConfirmouEu { get; set; }
        public bool ConfirmouOutro { get; set; }
        public string MeuLivro { get; set; } = string.Empty;
        public string LivroDele { get; set; } = string.Empty;
        public string OutroNome { get; set; } = string.Empty;
    }

}
