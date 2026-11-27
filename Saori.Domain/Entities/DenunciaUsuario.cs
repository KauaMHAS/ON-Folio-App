namespace Saori.Domain.Entities
{
    /// <summary>Registro de que um leitor já denunciou outro (só pode uma vez).</summary>
    public class DenunciaUsuario
    {
        public int IdDenunciaUsuario { get; set; }
        public int DenuncianteId { get; set; }
        public int DenunciadoId { get; set; }
        public int? ChamadoId { get; set; }
        public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
    }
}
