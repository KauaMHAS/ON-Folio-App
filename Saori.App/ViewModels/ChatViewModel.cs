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
    private readonly EncontroService _encontroService;
    private readonly MatchService _matchService;
    private bool _agindoEncontro;
    private IDispatcherTimer? _timer;
    private bool _atualizando;
    private int _ciclos;
    private string? _fotoUrlCarregada;

    public ChatViewModel(ChatService chatService, AuthService authService,
                         EncontroService encontroService, MatchService matchService)
    {
        _chatService = chatService;
        _authService = authService;
        _encontroService = encontroService;
        _matchService = matchService;
    }

    public ObservableCollection<MensagemChatDto> Mensagens { get; } = new();

    /// <summary>
    /// Avisa a tela que entraram mensagens novas.
    /// forcar = rolar até o fim mesmo se a pessoa estiver lendo lá em cima
    /// (1ª carga ou mensagem minha). animar = rolagem suave.
    /// </summary>
    public event Action<bool, bool>? MensagensChegaram;

    private bool _primeiraCarga = true;

    [ObservableProperty] private int idMatch;
    [ObservableProperty] private string textoNovo = string.Empty;
    [ObservableProperty] private CabecalhoChatDto? cabecalho;
    [ObservableProperty] private ImageSource? fotoOutro;

    // ===== Match cancelado: conversa bloqueada =====

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MatchAtivo))]
    private bool matchCancelado;

    public bool MatchAtivo => !MatchCancelado;

    [ObservableProperty] private string textoCancelado = string.Empty;

    private async Task AtualizarSituacaoMatchAsync()
    {
        var c = await _matchService.ObterConfirmacaoAsync(IdMatch);
        if (c is null) return; // falha de rede: mantém o que está na tela

        MatchCancelado = c.Cancelado;
        TextoCancelado = c.CanceladoPorMim
            ? "Você cancelou esse match. A conversa está encerrada."
            : "Você teve esse match cancelado. A conversa está encerrada.";
    }

    // ===== Encontro (proposta, aceite, cancelamento) =====

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemEncontro))]
    [NotifyPropertyChangedFor(nameof(SemEncontro))]
    [NotifyPropertyChangedFor(nameof(PropostaEnviada))]
    [NotifyPropertyChangedFor(nameof(PropostaRecebida))]
    [NotifyPropertyChangedFor(nameof(PodeCancelarEncontro))]
    [NotifyPropertyChangedFor(nameof(TituloEncontro))]
    [NotifyPropertyChangedFor(nameof(DetalheEncontro))]
    private EncontroDto? encontro;

    public bool TemEncontro => Encontro is not null;
    public bool SemEncontro => Encontro is null;
    public bool PropostaEnviada => Encontro is { Status: "Proposto", PropostoPorMim: true };
    public bool PropostaRecebida => Encontro is { Status: "Proposto", PropostoPorMim: false };
    public bool PodeCancelarEncontro => PropostaEnviada || Encontro is { Status: "Aceito" };

    public string TituloEncontro
    {
        get
        {
            var e = Encontro;
            if (e is null) return string.Empty;
            if (e.Status == "Aceito") return "Encontro combinado ✅";
            return e.PropostoPorMim
                ? "Você propôs um encontro · aguardando resposta"
                : $"{e.PropostoPorNome} propôs um encontro";
        }
    }

    public string DetalheEncontro => Encontro is null
        ? string.Empty
        : $"{Encontro.PontoNome} · {Encontro.QuandoFormatado}";

    private async Task AtualizarEncontroAsync()
    {
        var resposta = await _encontroService.ObterDoMatchAsync(IdMatch);
        if (resposta.Erro is not null) return; // falha de rede: mantém o que está na tela
        Encontro = resposta.Encontro;
    }

    [RelayCommand]
    private Task ProporEncontroAsync() =>
        Shell.Current.GoToAsync($"propor-encontro?idMatch={IdMatch}");

    [RelayCommand]
    private Task AceitarEncontroAsync() => AgirNoEncontroAsync(_encontroService.AceitarAsync);

    [RelayCommand]
    private Task RecusarEncontroAsync() => AgirNoEncontroAsync(_encontroService.RecusarAsync);

    [RelayCommand]
    private async Task CancelarEncontroAsync()
    {
        var confirmou = await Shell.Current.DisplayAlert(
            "Cancelar encontro",
            "Tem certeza? A outra pessoa será avisada.",
            "Cancelar encontro", "Voltar");

        if (confirmou) await AgirNoEncontroAsync(_encontroService.CancelarAsync);
    }

    private async Task AgirNoEncontroAsync(Func<int, Task<RespostaEncontro>> acao)
    {
        if (Encontro is null || _agindoEncontro) return;
        _agindoEncontro = true;
        try
        {
            var resposta = await acao(Encontro.IdEncontro);

            if (resposta.Erro is not null)
            {
                await Shell.Current.DisplayAlert("Encontro", resposta.Erro, "OK");
                return;
            }

            // Recusado/Cancelado deixam de ser "ativos": volta o botão "Combinar encontro"
            Encontro = resposta.Encontro is { Status: "Aceito" or "Proposto" } ? resposta.Encontro : null;
        }
        finally { _agindoEncontro = false; }
    }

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

            // Encontro e situação do match: na 1ª vez e depois a cada ~6 s
            if (_ciclos % 2 == 0)
            {
                await AtualizarSituacaoMatchAsync();
                if (MatchAtivo) await AtualizarEncontroAsync();
            }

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

    // Coloca a mensagem na posição certa: ordem pelo id do banco (que só cresce).
    // As que ainda estão enviando (id 0) ficam sempre no fim.
    private void InserirOrdenado(MensagemChatDto m)
    {
        var i = Mensagens.Count;
        while (i > 0 && (Mensagens[i - 1].IdMensagem == 0 || Mensagens[i - 1].IdMensagem > m.IdMensagem))
            i--;
        Mensagens.Insert(i, m);
    }

    // Só acrescenta o que ainda não está na tela, sempre na ordem certa. Nunca limpa a lista.
    private void MesclarMensagens(List<MensagemChatDto> doServidor)
    {
        var idsNaTela = Mensagens.Where(m => m.IdMensagem > 0).Select(m => m.IdMensagem).ToHashSet();
        var entrou = false;
        var algumaMinha = false;

        foreach (var m in doServidor.OrderBy(x => x.IdMensagem))
        {
            if (m.IdMensagem <= 0 || !idsNaTela.Add(m.IdMensagem)) continue;

            if (m.EnviadaPorMim)
            {
                // É a versão confirmada de uma mensagem que ainda aparece como "enviando": troca uma pela outra
                var pendente = Mensagens.FirstOrDefault(p => p.IdMensagem == 0 && p.Texto == m.Texto);
                if (pendente is not null) Mensagens.Remove(pendente);
                algumaMinha = true;
            }

            InserirOrdenado(m);
            entrou = true;
        }

        if (entrou)
        {
            MensagensChegaram?.Invoke(_primeiraCarga || algumaMinha, !_primeiraCarga);
        }
        else if (_primeiraCarga && Mensagens.Count > 0)
        {
            MensagensChegaram?.Invoke(true, false);
        }

        _primeiraCarga = false;
    }

    [RelayCommand]
    private async Task EnviarAsync()
    {
        if (MatchCancelado) return;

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
        MensagensChegaram?.Invoke(true, true); // mensagem minha: sempre desce até ela

        var resposta = await _chatService.EnviarAsync(IdMatch, texto);

        if (resposta is null)
        {
            Mensagens.Remove(provisoria);

            // Pode ter sido porque o match acabou de ser cancelado
            await AtualizarSituacaoMatchAsync();
            if (MatchCancelado)
            {
                await Shell.Current.DisplayAlert("Chat", TextoCancelado, "OK");
                return;
            }

            TextoNovo = texto; // devolve o texto para tentar de novo
            await Shell.Current.DisplayAlert("Chat", "Não foi possível enviar a mensagem.", "OK");
            return;
        }

        resposta.EnviadaPorMim = true; // fui eu que enviei, não depende do servidor

        // A provisória sai (se o atualizador já não tirou) e a confirmada entra na posição certa
        Mensagens.Remove(provisoria);
        if (!Mensagens.Any(m => m.IdMensagem == resposta.IdMensagem))
            InserirOrdenado(resposta);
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