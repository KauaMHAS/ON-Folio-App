using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;
using System.Collections.ObjectModel;

namespace Saori.App.ViewModels;

[QueryProperty(nameof(IdMatch), "idMatch")]
public partial class ChatViewModel : ObservableObject
{
    private readonly ChatService _chatService;
    private IDispatcherTimer? _timer;

    public ChatViewModel(ChatService chatService) => _chatService = chatService;

    public ObservableCollection<Models.MensagemChatDto> Mensagens { get; } = new();

    [ObservableProperty] private CabecalhoChatDto? cabecalho;

    [ObservableProperty] private int idMatch;
    [ObservableProperty] private string textoNovo = string.Empty;

    [RelayCommand]
    private async Task CarregarAsync()
    {

        
        if (IdMatch == 0) return;
        var lista = await _chatService.ListarAsync(IdMatch);

        Cabecalho ??= await _chatService.ObterCabecalhoAsync(IdMatch);

        Mensagens.Clear();
        foreach (var m in lista) Mensagens.Add(m);
    }

    [RelayCommand]
    private async Task EnviarAsync()
    {
        if (string.IsNullOrWhiteSpace(TextoNovo)) return;

        var texto = TextoNovo;
        TextoNovo = string.Empty;

        var mensagem = await _chatService.EnviarAsync(IdMatch, texto);
        if (mensagem is not null) Mensagens.Add(mensagem);
    }

    public void IniciarAtualizacaoAutomatica()
    {
        _timer = Application.Current!.Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(3);
        _timer.Tick += async (s, e) => await CarregarAsync();
        _timer.Start();
    }

    public void PararAtualizacaoAutomatica() => _timer?.Stop();

    [RelayCommand]
    private async Task VerPerfilAsync()
    {
        if (Cabecalho is null) return;
        await Shell.Current.GoToAsync($"perfil-publico?idLeitor={Cabecalho.IdLeitor}&idMatch={IdMatch}");
    }
}