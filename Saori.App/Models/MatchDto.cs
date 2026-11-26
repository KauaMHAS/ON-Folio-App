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

        // Match cancelado por uma das pessoas
        public bool Cancelado { get; set; }
        public bool CanceladoPorMim { get; set; }

        // Mensagens que a outra pessoa mandou e eu ainda não vi
        public int NaoLidas { get; set; }

        [JsonIgnore] public bool TemNaoLidas => NaoLidas > 0 && !Cancelado;
        [JsonIgnore] public string TextoNaoLidas => NaoLidas > 99 ? "+99" : $"+{NaoLidas}";

        // A seta some quando aparece o contador (ou quando está cancelado)
        [JsonIgnore] public bool MostrarSeta => !Cancelado && !TemNaoLidas;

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

        public string Subtitulo =>
            !Cancelado ? $"Tem interesse em {LivroQueEuOfereco}" :
            CanceladoPorMim ? "Você cancelou esse match" :
            "Você teve esse match cancelado";

        public string SubtituloFinalizada => $"{LivroQueEuOfereco} ↔ {LivroQueEuGanho}";

        public string ConcluidaTexto => DataConclusao is null
            ? string.Empty
            : $"✓ Concluída em {DataConclusao.Value.ToLocalTime():dd/MM/yyyy}";

        public string StatusConfirmacao =>
            ConfirmouOutro && !ConfirmouEu ? $"✓ {OutroLeitorNome} confirmou a troca. Falta você!" :
            ConfirmouEu && !ConfirmouOutro ? $"⏳ Aguardando {OutroLeitorNome} confirmar" :
            string.Empty;

        public bool TemStatusConfirmacao => !Concluida && !Cancelado && StatusConfirmacao.Length > 0;

        // Conversa só abre se o match ainda estiver ativo
        [JsonIgnore] public bool Ativo => !Cancelado;
        [JsonIgnore] public double OpacidadeCartao => Cancelado ? 0.5 : 1.0;

        // Menu ⋮ "Apagar conversa": match cancelado, ou troca finalizada já avaliada
        [JsonIgnore] public bool PodeApagar => Cancelado || (Concluida && MinhaNota is not null);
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
        public bool Cancelado { get; set; }
        public bool CanceladoPorMim { get; set; }
    }

}
