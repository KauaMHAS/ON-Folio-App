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

    public TrocasViewModel(MatchService matchService, AuthService authService)
    {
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

        // Cancelados ficam em Conversas (acinzentados, no fim da lista)
        Conversas.Clear();
        foreach (var m in matches.Where(m => !m.Concluida)) Conversas.Add(m);

        Finalizadas.Clear();
        foreach (var m in matches.Where(m => m.Concluida).OrderByDescending(m => m.DataConclusao))
            Finalizadas.Add(m);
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

    // ===== Menu ⋮ =====

    [RelayCommand]
    private async Task AbrirOpcoesAsync(MatchDto match)
    {
        if (!match.PodeApagar) return;

        var escolha = await Shell.Current.DisplayActionSheet(
            match.OutroLeitorNome, "Voltar", null, "🗑  Apagar conversa");
        if (escolha != "🗑  Apagar conversa") return;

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
