using System.Text.Json.Serialization;

namespace Saori.App.Models;

public class NotificacaoDto
{
    public int IdNotificacao { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public int? ReferenciaId { get; set; }
    public string Mensagem { get; set; } = string.Empty;
    public bool Lida { get; set; }
    public string TempoRelativo { get; set; } = string.Empty;

    [JsonIgnore] public bool Nova => !Lida;

    [JsonIgnore]
    public string Icone => Tipo switch
    {
        "match" => "🔥",
        "mensagem" => "💬",
        "confirmacao" => "⏳",
        "concluida" => "✅",
        "avaliacao" => "⭐",
        _ => "🔔"
    };
}