using Microsoft.AspNetCore.Http;

namespace Saori.Api.LivroDtos
{
    public class AtualizarDisponibilidadeRequestDto
    {
        public string StatusLivroId { get; set; } = string.Empty;
    }
}
