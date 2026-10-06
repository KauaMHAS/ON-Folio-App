using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class Curtida
    {
        public int IdCurtida { get; set; }
        public string Tipo { get; set; } = "Like"; // "Like" ou "Pass"
        public DateTime DataAcao { get; set; } = DateTime.UtcNow;

        public int LeitorId { get; set; }
        public Leitor Leitor { get; set; } = null!;

        public int LivroId { get; set; }
        public Livro Livro { get; set; } = null!;

        public int? LivroOferecidoId { get; set; }
    }
}
