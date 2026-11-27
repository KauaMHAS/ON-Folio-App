using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class TrocasViewModel : ObservableObject
{
    private readonly MatchService _matchService;
    private readonly AuthService _authService;
    private readonly BloqueioService _bloqueioService;

    public TrocasViewModel(MatchService matchService, AuthService authService, BloqueioService bloqueioService)
    {
        _bloqueioService = bloqueioService;
        _matchService = matchService;
        _authService = authService;
    }

    public ObservableCollection<MatchDto> Conversas { get; } = new();
    public ObservableCollection<MatchDto> Finalizadas { get; } = new();

    [ObservableProperty]
    private string iconeTrocas = "icone_trocas.png";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AbaConversasAtiva))]
    [NotifyPropertyChangedFor(nameof(AbaFinalizadasAtiva))]
    private bool mostrandoConversas = true;

    public bool AbaConversasAtiva => MostrandoConversas;
    public bool AbaFinalizadasAtiva => !MostrandoConversas;

    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var matches = await _matchService.ListarAsync();

        // Baixa fotos e capas pelo HttpClient do app, em paralelo
        await Task.WhenAll(matches.Select(async m =>
        {
            m.OutroLeitorFoto = await _authService.BaixarImagemAsync(m.OutroLeitorFotoUrl);
            m.CapaLivro = await _authService.BaixarImagemAsync(m.CapaLivroQueEuGanho);
            if (m.Concluida)
                m.CapaMeuLivro = await _authService.BaixarImagemAsync(m.CapaLivroQueEuOfereco);
        }));
        Carregando = false;

        // Conversas: com mensagem nova primeiro, cancelados no fim
        Conversas.Clear();
        foreach (var m in matches.Where(m => !m.Concluida)
                                 .OrderBy(m => m.Cancelado)
                                 .ThenByDescending(m => m.TemNaoLidas))
            Conversas.Add(m);

        IniciarAtualizacaoDosContadores();

        Finalizadas.Clear();
        foreach (var m in matches.Where(m => m.Concluida).OrderByDescending(m => m.DataConclusao))
            Finalizadas.Add(m);
    }

    // ===== Contador de mensagens novas (+1, +2...) ao vivo =====
    // Enquanto a tela de Trocas está aberta, confere a cada 5 s se chegou mensagem.

    private IDispatcherTimer? _timer;
    private bool _atualizandoContadores;

    private void IniciarAtualizacaoDosContadores()
    {
        if (_timer is not null) return;

        _timer = Application.Current!.Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(5);
        _timer.Tick += async (_, _) => await AtualizarContadoresAsync();
        _timer.Start();
    }

    private void PararAtualizacaoDosContadores()
    {
        _timer?.Stop();
        _timer = null;
    }

    private async Task AtualizarContadoresAsync()
    {
        // Saiu da tela de Trocas (abriu um chat, trocou de aba...): para de consultar.
        // Ao voltar, o CarregarAsync liga de novo.
        if (Shell.Current?.CurrentPage?.BindingContext != this)
        {
            PararAtualizacaoDosContadores();
            return;
        }

        if (_atualizandoContadores || Carregando) return;
        _atualizandoContadores = true;
        try
        {
            var doServidor = (await _matchService.ListarAsyncSilencioso())
                .ToDictionary(m => m.IdMatch);

            var mudou = false;
            for (var i = 0; i < Conversas.Count; i++)
            {
                var atual = Conversas[i];
                if (!doServidor.TryGetValue(atual.IdMatch, out var novo) || novo.NaoLidas == atual.NaoLidas)
                    continue;

                // Reaproveita as imagens já baixadas e troca o item para a tela redesenhar
                novo.OutroLeitorFoto = atual.OutroLeitorFoto;
                novo.CapaLivro = atual.CapaLivro;
                novo.CapaMeuLivro = atual.CapaMeuLivro;
                Conversas[i] = novo;
                mudou = true;
            }

            // Conversa que recebeu mensagem sobe para o topo
            if (mudou)
            {
                var ordenadas = Conversas.OrderBy(m => m.Cancelado).ThenByDescending(m => m.TemNaoLidas).ToList();
                for (var i = 0; i < ordenadas.Count; i++)
                {
                    var antigo = Conversas.IndexOf(ordenadas[i]);
                    if (antigo != i) Conversas.Move(antigo, i);
                }
            }
        }
        catch { /* sem internet: tenta de novo no próximo ciclo */ }
        finally { _atualizandoContadores = false; }
    }

    [RelayCommand] private void MostrarConversas() => MostrandoConversas = true;
    [RelayCommand] private void MostrarFinalizadas() => MostrandoConversas = false;

    [RelayCommand]
    private async Task AbrirChatAsync(MatchDto match)
    {
        // Match cancelado: a conversa fica bloqueada para os dois
        if (match.Cancelado) return;

        await Shell.Current.GoToAsync($"chat?idMatch={match.IdMatch}");
    }

    // ===== Menu ⋮ (bloquear, denunciar e apagar conversa) =====
    // Fica aqui na lista para funcionar mesmo depois do match cancelado,
    // quando a conversa já não abre mais.

    private const string ApagarConversa = "🗑  Apagar conversa";

    [RelayCommand]
    private async Task AbrirOpcoesAsync(MatchDto match)
    {
        var extras = new List<(string, Func<Task>)>();
        if (match.PodeApagar)
            extras.Add((ApagarConversa, () => ApagarAsync(match)));

        await AcoesUsuario.MostrarMenuAsync(
            _bloqueioService,
            match.OutroLeitorId,
            match.OutroLeitorNome,
            match.IdMatch,
            extras: extras,
            depoisDeBloquear: () => CarregarAsync()); // o match vira "cancelado" na lista
    }

    private async Task ApagarAsync(MatchDto match)
    {
        var ok = await Shell.Current.DisplayAlert(
            "Apagar conversa",
            $"A conversa com {match.OutroLeitorNome} vai sumir da sua lista. " +
            "Para a outra pessoa nada muda. Isso não pode ser desfeito.",
            "Apagar", "Voltar");
        if (!ok) return;

        var erro = await _matchService.ApagarConversaAsync(match.IdMatch);
        if (erro is not null)
        {
            await Shell.Current.DisplayAlert("Apagar conversa", erro, "OK");
            return;
        }

        Conversas.Remove(match);
        Finalizadas.Remove(match);
    }

    [RelayCommand]
    private async Task AbrirTrocaAsync(MatchDto match)
        => await Shell.Current.GoToAsync("troca-concluida",
            new ShellNavigationQueryParameters { { "troca", match } });
}
