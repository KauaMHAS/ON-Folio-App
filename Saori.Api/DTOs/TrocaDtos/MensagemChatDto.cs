namespace Saori.Api.DTOs.TrocaDtos
{

    public class MensagemChatDto
    {
        public int IdMensagem { get; set; }
        public string Texto { get; set; } = string.Empty;
        public DateTime DataEnvio { get; set; }
        public bool EnviadaPorMim { get; set; }
        public string HoraFormatada { get; set; } = string.Empty;
    }
}
