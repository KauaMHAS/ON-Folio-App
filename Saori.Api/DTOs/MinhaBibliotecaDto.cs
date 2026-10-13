namespace Saori.Api.DTOs
{
    public class MinhaBibliotecaDto
    {
        public string Email { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? MotivoRecusa { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string? Estado { get; set; }   // NOVO
        public string Tipo { get; set; } = string.Empty;
        public string? Telefone { get; set; }
        public string Responsavel { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public string? HorarioFuncionamento { get; set; }
        public string? FotoUrl { get; set; }
    }

}
