namespace Saori.Api.DTOs
{
    public class PreferenciasDto
    {
        public List<string> Generos { get; set; } = new();
        public List<string> Autores { get; set; } = new();
        public List<string> Idiomas { get; set; } = new();
        public string? FaixaEtariaPreferida { get; set; }
        public List<BloqueioDto> Bloqueios { get; set; } = new();
    }
}
