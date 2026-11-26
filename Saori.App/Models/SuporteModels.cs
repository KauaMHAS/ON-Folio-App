using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Saori.App.Models;

// ===== Chamados (vêm da API) =====

public class ChamadoResumoDto
{
    public int IdChamado { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public string Assunto { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime DataCriacao { get; set; }
    public DateTime DataAtualizacao { get; set; }
    public bool RespostaNova { get; set; }
    public string? UltimaMensagem { get; set; }

    [JsonIgnore]
    public string StatusTexto => Status switch
    {
        "Aberto" => "Aguardando o suporte",
        "Respondido" => "Respondido",
        "Resolvido" => "Resolvido",
        _ => Status
    };

    [JsonIgnore] public bool Resolvido => Status == "Resolvido";
    [JsonIgnore] public string DataTexto => DataAtualizacao.ToLocalTime().ToString("dd/MM 'às' HH:mm");
    [JsonIgnore] public string Numero => $"#{IdChamado}";
}

public class ChamadoDetalheDto : ChamadoResumoDto
{
    public string? PrintUrl { get; set; }
    public string? InfoDispositivo { get; set; }
    public List<MensagemSuporteDto> Mensagens { get; set; } = new();
}

public class MensagemSuporteDto
{
    public int IdMensagem { get; set; }
    public string Texto { get; set; } = string.Empty;
    public bool DoSuporte { get; set; }
    public DateTime DataEnvio { get; set; }

    [JsonIgnore] public bool MinhaMensagem => !DoSuporte;
    [JsonIgnore] public string Autor => DoSuporte ? "Suporte On-Fólio" : "Você";
    [JsonIgnore] public string HoraTexto => DataEnvio.ToLocalTime().ToString("dd/MM HH:mm");
}

// ===== Central de Ajuda (fixa no app) =====

public partial class PerguntaFaq : ObservableObject
{
    public string Pergunta { get; init; } = string.Empty;
    public string Resposta { get; init; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Simbolo))]
    private bool aberta;

    public string Simbolo => Aberta ? "−" : "+";
}

public class SecaoFaq
{
    public string Icone { get; init; } = string.Empty;
    public string Titulo { get; init; } = string.Empty;
    public List<PerguntaFaq> Perguntas { get; init; } = new();
}

public partial class OpcaoCategoria : ObservableObject
{
    public string Nome { get; init; } = string.Empty;
    public string Icone { get; init; } = string.Empty;

    [ObservableProperty] private bool selecionada;
}
