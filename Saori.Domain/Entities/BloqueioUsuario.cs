namespace Saori.Domain.Entities
{
    /// <summary>
    /// Um leitor bloqueou outro: os dois deixam de se ver no Match e não conversam mais.
    /// (A entidade Bloqueio é outra coisa: títulos/autores bloqueados nas preferências.)
    /// </summary>
    public class BloqueioUsuario
    {
        public int IdBloqueioUsuario { get; set; }
        public int BloqueadorId { get; set; }
        public int BloqueadoId { get; set; }
        public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
    }
}
