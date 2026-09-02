using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class MensagemChat
    {
        public int IdMensagem { get; set; }
        public string Texto { get; set; } = string.Empty;
        public DateTime DataEnvio { get; set; } = DateTime.UtcNow;
        public bool Lida { get; set; }

        public int MatchId { get; set; }
        public Match Match { get; set; } = null!;

        public int LeitorRemetenteId { get; set; }
        public Leitor LeitorRemetente { get; set; } = null!;
    }
}
