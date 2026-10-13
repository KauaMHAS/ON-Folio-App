namespace Saori.Api.DTOs
{
    public class CadastroBibliotecaRequestDto
    {
        public string Nome { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;   // NOVO
        public string Tipo { get; set; } = "Biblioteca";
        public string? Telefone { get; set; }
        public string Responsavel { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public string? HorarioFuncionamento { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
        public IFormFile? Foto { get; set; }
    }

}
