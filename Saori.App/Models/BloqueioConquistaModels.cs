using System.Text.Json.Serialization;

namespace Saori.App.Models;

public class UsuarioBloqueadoDto
{
    public int IdLeitor { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? FotoUrl { get; set; }
    public DateTime DataBloqueio { get; set; }

    [JsonIgnore] public ImageSource? Foto { get; set; }
    [JsonIgnore] public string Iniciais => string.IsNullOrWhiteSpace(Nome) ? "?" : Nome.Trim()[..1].ToUpperInvariant();
    [JsonIgnore] public bool SemFoto => Foto is null;
    [JsonIgnore] public string DataTexto => $"Bloqueado em {DataBloqueio.ToLocalTime():dd/MM/yyyy}";
}

/// <summary>Uma conquista do perfil (calculada pela API).</summary>
public class ConquistaDto
{
    public string Chave { get; set; } = string.Empty;
    public string Icone { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public int Atual { get; set; }
    public int Meta { get; set; }
    public bool Conquistada { get; set; }

    [JsonIgnore] public bool Bloqueada => !Conquistada;
    [JsonIgnore] public double Progresso => Meta <= 0 ? 0 : Math.Clamp((double)Atual / Meta, 0, 1);
    [JsonIgnore] public string TextoProgresso => Conquistada ? "✓ Conquistada" : $"{Atual}/{Meta}";
}
