namespace Saori.Api.DTOs.MatchDtos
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
        public string? CapaLivroQueEuGanho { get; set; }
        public bool TemMensagens { get; set; }
        public string TempoRelativo { get; set; } = string.Empty;

        // dentro de MatchDto:
        public string? CapaLivroQueEuOfereco { get; set; }
        public string AutorLivroQueEuOfereco { get; set; } = string.Empty;
        public string AutorLivroQueEuGanho { get; set; } = string.Empty;
        public bool Concluida { get; set; }
        public DateTime? DataConclusao { get; set; }
        public bool ConfirmouEu { get; set; }
        public bool ConfirmouOutro { get; set; }

        public int? MinhaNota { get; set; }
        public string? MeuComentario { get; set; }

        // Match cancelado por uma das pessoas
        public bool Cancelado { get; set; }
        public bool CanceladoPorMim { get; set; }

        // Quantas mensagens a outra pessoa mandou que eu ainda não vi
        public int NaoLidas { get; set; }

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

}
