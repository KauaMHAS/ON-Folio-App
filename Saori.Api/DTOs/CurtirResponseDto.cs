namespace Saori.Api.DTOs
{
    public class CurtirResponseDto
    {
        public bool DeuMatch { get; set; }
        public int? IdMatch { get; set; }
        public string? OutroLeitorNome { get; set; }
        public string? MeuLivroTitulo { get; set; }
        public string? LivroDeleTitulo { get; set; }
        public string? MinhaFotoLivroUrl { get; set; }
        public string? FotoLivroDeleUrl { get; set; }
    }
}
