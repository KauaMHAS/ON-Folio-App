using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class CadastroRequest
    {
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
        public string? Estado { get; set; }
    }
}
