namespace Saori.App.Models
{
    public class CabecalhoChatDto
    {
        public int IdLeitor { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? FotoUrl { get; set; }
        public bool Online { get; set; }
        public string StatusPresenca { get; set; } = "Offline";
    }
}
