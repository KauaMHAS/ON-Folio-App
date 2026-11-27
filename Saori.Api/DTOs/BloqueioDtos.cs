namespace Saori.Api.DTOs;

public class UsuarioBloqueadoDto
{
    public int IdLeitor { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? FotoUrl { get; set; }
    public DateTime DataBloqueio { get; set; }
}

public class BloquearRequestDto
{
    public int IdLeitor { get; set; }
}

public class DenunciarRequestDto
{
    public int IdLeitor { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public int? IdMatch { get; set; }
    public bool TambemBloquear { get; set; }
}

public static class Denuncia
{
    public static readonly string[] Motivos =
    {
        "Comportamento ofensivo",
        "Assédio",
        "Golpe ou fraude",
        "Perfil falso",
        "Não compareceu ao encontro",
        "Outro"
    };
}
