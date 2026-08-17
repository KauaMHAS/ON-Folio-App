using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class StatusTroca
    {
        public int IdStatusTroca { get; set; }
        public string Descricao { get; set; } = string.Empty; // ex: "Agendada", "Concluida", "Cancelada"

        public ICollection<Troca> Trocas { get; set; } = new List<Troca>();
    }
}
