using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

[QueryProperty(nameof(IdMatch), "idMatch")]
public partial class ChatViewModel : ObservableObject
{
    private readonly ChatService _chatService;
    private readonly AuthService _authService;
    private IDispatcherTimer? _timer;
    private bool _atualizando;
    private int _ciclos;
    private string? _fotoUrlCarregada;

    public ChatViewModel(ChatService chatService, AuthService authService)
    {
        _chatService = chatService;
        _authService = authService;
    }

    public ObservableCollection<MensagemChatDto> Mensagens { get; } = new();

    [ObservableProperty] private int idMatch;
    [ObservableProperty] private string textoNovo = string.Empty;
    [ObservableProperty] private CabecalhoChatDto? cabecalho;
    [ObservableProperty] private ImageSource? fotoOutro;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        if (IdMatch == 0 || _atualizando) return; // evita chamadas sobrepostas do timer
        _atualizando = true;
        try
        {
            // Cabeçalho (nome, foto, online/offline): na 1ª vez e depois a cada ~15 s
            if (Cabecalho is null || _ciclos % 5 == 0)
                await AtualizarCabecalhoAsync();
            _ciclos++;

            var doServidor = await _chatService.ListarAsync(IdMatch);
            MesclarMensagens(doServidor);
        }
        finally { _atualizando = false; }
    }

    private async Task AtualizarCabecalhoAsync()
    {
        var novo = await _chatService.ObterCabecalhoAsync(IdMatch);
        if (novo is null) return;

        Cabecalho = novo;

        if (novo.FotoUrl != _fotoUrlCarregada)
        {
            FotoOutro = await _authService.BaixarImagemAsync(novo.FotoUrl);
            _fotoUrlCarregada = novo.FotoUrl;
        }
    }

    // Só acrescenta o que ainda não está na tela. Nunca limpa a lista.
    private void MesclarMensagens(List<MensagemChatDto> doServidor)
    {
        var idsNaTela = Mensagens.Where(m => m.IdMensagem > 0).Select(m => m.IdMensagem).ToHashSet();
        var temEnvioPendente = Mensagens.Any(m => m.IdMensagem == 0);

        foreach (var m in doServidor)
        {
            if (idsNaTela.Contains(m.IdMensagem)) continue;
            if (temEnvioPendente && m.EnviadaPorMim) continue; // a do envio em andamento será substituída
            Mensagens.Add(m);
        }
    }

    [RelayCommand]
    private async Task EnviarAsync()
    {
        var texto = TextoNovo?.Trim();
        if (string.IsNullOrEmpty(texto)) return;

        TextoNovo = string.Empty;

        // Aparece na hora, já do lado direito. IdMensagem 0 = ainda não confirmada.
        // HoraFormatada fica vazia de propósito: o relógio do emulador pode diferir do servidor.
        var provisoria = new MensagemChatDto
        {
            IdMensagem = 0,
            Texto = texto,
            DataEnvio = DateTime.UtcNow,
            EnviadaPorMim = true
        };
        Mensagens.Add(provisoria);

        var resposta = await _chatService.EnviarAsync(IdMatch, texto);

        if (resposta is null)
        {
            Mensagens.Remove(provisoria);
            TextoNovo = texto; // devolve o texto para tentar de novo
            await Shell.Current.DisplayAlert("Chat", "Não foi possível enviar a mensagem.", "OK");
            return;
        }

        // Diagnóstico: mostra o que o servidor devolveu antes de eu corrigir
        System.Diagnostics.Debug.WriteLine($"[CHAT] servidor devolveu EnviadaPorMim={resposta.EnviadaPorMim}");

        resposta.EnviadaPorMim = true; // fui eu que enviei, não depende do servidor

        var jaVeioNoAtualizador = Mensagens.Any(m => m.IdMensagem == resposta.IdMensagem);
        var indice = Mensagens.IndexOf(provisoria);

        if (jaVeioNoAtualizador) Mensagens.Remove(provisoria);
        else if (indice >= 0) Mensagens[indice] = resposta;
        else Mensagens.Add(resposta);
    }

    [RelayCommand]
    private async Task VerPerfilAsync()
    {
        if (Cabecalho is null) return;
        await Shell.Current.GoToAsync($"perfil-publico?idLeitor={Cabecalho.IdLeitor}&idMatch={IdMatch}");
    }

    public void IniciarAtualizacaoAutomatica()
    {
        PararAtualizacaoAutomatica();
        _timer = Application.Current!.Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(3);
        _timer.Tick += async (s, e) => await CarregarAsync();
        _timer.Start();
    }

    public void PararAtualizacaoAutomatica()
    {
        _timer?.Stop();
        _timer = null;
    }
}