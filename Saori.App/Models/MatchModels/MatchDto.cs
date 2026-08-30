using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models.MatchModels
{
    public class MatchDto
    {
        public int IdMatch { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime DataCriacao { get; set; }
        public string OutroLeitorNome { get; set; } = string.Empty;
        public string LivroQueEuOfereco { get; set; } = string.Empty;
        public string LivroQueEuGanho { get; set; } = string.Empty;
    }
}
