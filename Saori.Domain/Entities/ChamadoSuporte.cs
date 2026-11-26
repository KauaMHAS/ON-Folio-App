namespace Saori.Domain.Entities
{
    /// <summary>Um pedido de ajuda aberto por um leitor no app.</summary>
    public class ChamadoSuporte
    {
        public int IdChamado { get; set; }

        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;

        public string Categoria { get; set; } = string.Empty;
        public string Assunto { get; set; } = string.Empty;
        public string Status { get; set; } = "Aberto"; // Aberto | Respondido | Resolvido

        public string? PrintUrl { get; set; }
        public string? InfoDispositivo { get; set; }

        /// <summary>false quando o suporte respondeu e o leitor ainda não viu.</summary>
        public bool LidoPeloLeitor { get; set; } = true;

        public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
        public DateTime DataAtualizacao { get; set; } = DateTime.UtcNow;

        public List<MensagemSuporte> Mensagens { get; set; } = new();
    }

    /// <summary>Uma mensagem da conversa de um chamado (do leitor ou do suporte).</summary>
    public class MensagemSuporte
    {
        public int IdMensagem { get; set; }

        public int ChamadoId { get; set; }
        public ChamadoSuporte Chamado { get; set; } = null!;

        public string Texto { get; set; } = string.Empty;
        public bool DoSuporte { get; set; }
        public int? AutorId { get; set; }
        public DateTime DataEnvio { get; set; } = DateTime.UtcNow;
    }
}
