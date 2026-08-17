using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models
{
    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public UsuarioDto Usuario { get; set; } = null!;
    }
}
