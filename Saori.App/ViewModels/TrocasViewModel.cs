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

        Conversas.Clear();
        foreach (var m in matches.Where(m => !m.Concluida)) Conversas.Add(m);

        Finalizadas.Clear();
        foreach (var m in matches.Where(m => m.Concluida).OrderByDescending(m => m.DataConclusao))
            Finalizadas.Add(m);
    }

    [RelayCommand] private void MostrarConversas() => MostrandoConversas = true;
    [RelayCommand] private void MostrarFinalizadas() => MostrandoConversas = false;

    [RelayCommand]
    private async Task VoltarAsync() => await Shell.Current.GoToAsync("//app/home");

    [RelayCommand]
    private async Task AbrirChatAsync(MatchDto match)
        => await Shell.Current.GoToAsync($"chat?idMatch={match.IdMatch}");

    [RelayCommand]
    private async Task AbrirTrocaAsync(MatchDto match)
        => await Shell.Current.GoToAsync("troca-concluida",
            new ShellNavigationQueryParameters { { "troca", match } });
}