using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class Notificacao
    {
        public int IdNotificacao { get; set; }
        public string Mensagem { get; set; } = string.Empty;
        public DateTime DataEnvio { get; set; } = DateTime.UtcNow;
        public bool Lida { get; set; } = false;

        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;
    }
}
