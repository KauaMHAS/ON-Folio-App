namespace Saori.Domain.Entities
{
    /// <summary>Um celular de um leitor que recebe notificações push (token do Firebase).</summary>
    public class DispositivoPush
    {
        public int IdDispositivo { get; set; }
        public int LeitorId { get; set; }
        public string Token { get; set; } = string.Empty;
        public string Plataforma { get; set; } = "android";
        public DateTime DataAtualizacao { get; set; } = DateTime.UtcNow;
    }
}
