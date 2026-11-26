using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

/// <summary>Um chamado aberto: dados, print e conversa com o suporte.</summary>
[QueryProperty(nameof(IdChamado), "idChamado")]
public partial class ChamadoViewModel : ObservableObject
{
    private readonly SuporteService _suporte;
    private readonly AuthService _authService;
    private IDispatcherTimer? _timer;
    private bool _atualizando;
    private string? _printCarregado;

    public ChamadoViewModel(SuporteService suporte, AuthService authService)
    {
        _suporte = suporte;
        _authService = authService;
    }

    [ObservableProperty] private int idChamado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Titulo))]
    [NotifyPropertyChangedFor(nameof(Subtitulo))]
    [NotifyPropertyChangedFor(nameof(Resolvido))]
    [NotifyPropertyChangedFor(nameof(Status))]
    private ChamadoDetalheDto? chamado;

    public string Titulo => Chamado?.Assunto ?? "Chamado";
    public string Subtitulo => Chamado is null ? string.Empty : $"{Chamado.Numero} · {Chamado.Categoria}";
    public string Status => Chamado?.Status ?? string.Empty;
    public bool Resolvido => Chamado?.Resolvido == true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemPrint))]
    private ImageSource? printImagem;

    public bool TemPrint => PrintImagem is not null;

    public ObservableCollection<MensagemSuporteDto> Mensagens { get; } = new();

    [ObservableProperty] private string textoNovo = string.Empty;
    [ObservableProperty] private bool enviando;
    [ObservableProperty] private bool carregando = true;

    /// <summary>A tela rola até a última mensagem quando chega coisa nova.</summary>
    public event Action? MensagensMudaram;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        if (IdChamado == 0 || _atualizando) return;
        _atualizando = true;
        try
        {
            var detalhe = await _suporte.ObterAsync(IdChamado);
            Carregando = false;
            if (detalhe is null) return;

            Chamado = detalhe;

            if (detalhe.PrintUrl != _printCarregado)
            {
                PrintImagem = await _authService.BaixarImagemAsync(detalhe.PrintUrl);
                _printCarregado = detalhe.PrintUrl;
            }

            // Só acrescenta as mensagens que ainda não estão na tela
            var naTela = Mensagens.Select(m => m.IdMensagem).ToHashSet();
            var novas = detalhe.Mensagens.Where(m => !naTela.Contains(m.IdMensagem)).ToList();
            foreach (var m in novas) Mensagens.Add(m);

            if (novas.Count > 0) MensagensMudaram?.Invoke();
        }
        finally { _atualizando = false; }
    }

    [RelayCommand]
    private async Task EnviarAsync()
    {
        var texto = TextoNovo?.Trim();
        if (string.IsNullOrEmpty(texto) || Enviando) return;

        Enviando = true;
        var (mensagem, erro) = await _suporte.ResponderAsync(IdChamado, texto);
        Enviando = false;

        if (mensagem is null)
        {
            await Shell.Current.DisplayAlert("Suporte", erro ?? "Não foi possível enviar.", "OK");
            return;
        }

        TextoNovo = string.Empty;
        if (Mensagens.All(m => m.IdMensagem != mensagem.IdMensagem)) Mensagens.Add(mensagem);
        MensagensMudaram?.Invoke();

        // Responder reabre o chamado (volta para "Aguardando o suporte")
        await CarregarAsync();
    }

    [RelayCommand]
    private async Task VerPrintAsync()
    {
        if (Chamado?.PrintUrl is { } url)
            await Launcher.Default.OpenAsync(url);
    }

    [RelayCommand] private Task VoltarAsync() => Shell.Current.GoToAsync("..");

    // Enquanto a tela está aberta, confere respostas novas a cada 10 s
    public void IniciarAtualizacao()
    {
        PararAtualizacao();
        _timer = Application.Current!.Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(10);
        _timer.Tick += async (_, _) => await CarregarAsync();
        _timer.Start();
    }

    public void PararAtualizacao()
    {
        _timer?.Stop();
        _timer = null;
    }
}
