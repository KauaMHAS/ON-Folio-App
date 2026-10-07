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

        public string Tipo { get; set; } = "geral";   // match | mensagem | confirmacao | concluida | avaliacao
        public int? ReferenciaId { get; set; }        // id do match
        public int Quantidade { get; set; } = 1;      // usado no agrupamento de mensagens
    }
}
