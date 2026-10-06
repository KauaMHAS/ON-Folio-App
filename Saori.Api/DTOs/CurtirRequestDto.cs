namespace Saori.Api.DTOs
{
    public class CurtirRequestDto
    {
        public int IdLivro { get; set; }
        public string Tipo { get; set; } = "Like"; // "Like" ou "Pass"

        public int? IdLivroOferecido { get; set; }
    }
}
