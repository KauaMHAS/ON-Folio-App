using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class AtualizarPerfilRequest
    {
        public string Nome { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string? Estado { get; set; }
    }
}
