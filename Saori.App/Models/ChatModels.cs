using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.App.Models;

public class MensagemChatDto
{
    public int IdMensagem { get; set; }
    public string Texto { get; set; } = string.Empty;
    public DateTime DataEnvio { get; set; }
    public bool EnviadaPorMim { get; set; }

    public string HoraFormatada { get; set; } = string.Empty;
}