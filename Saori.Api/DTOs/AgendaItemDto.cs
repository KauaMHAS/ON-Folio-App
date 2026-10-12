namespace Saori.Api.DTOs
{
    public class AgendaItemDto
    {
        public int IdEncontro { get; set; }
        public DateTime DataHora { get; set; }           // UTC
        public string LeitorANome { get; set; } = string.Empty;
        public string LivroATitulo { get; set; } = string.Empty;
        public string LeitorBNome { get; set; } = string.Empty;
        public string LivroBTitulo { get; set; } = string.Empty;
        public bool TrocaConcluida { get; set; }
    }
}
