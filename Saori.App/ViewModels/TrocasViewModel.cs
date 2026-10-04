using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class TrocasViewModel : ObservableObject
{
    private readonly TrocaService _trocaService;
    private readonly MatchService _matchService;

    public TrocasViewModel(TrocaService trocaService, MatchService matchService)
    {
        _trocaService = trocaService;
        _matchService = matchService;
    }

    private static readonly string[] EmAndamentoStatus = { "Agendada", "EmAndamento" };

    public ObservableCollection<MatchDto> Conversas { get; } = new();
    public ObservableCollection<TrocaDto> Finalizadas { get; } = new();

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
        var trocas = await _trocaService.ListarAsync();
        Carregando = false;

        Conversas.Clear();
        foreach (var m in matches) Conversas.Add(m);

        Finalizadas.Clear();
        foreach (var t in trocas.Where(t => !EmAndamentoStatus.Contains(t.Status)))
            Finalizadas.Add(t);
    }

    [RelayCommand] private void MostrarConversas() => MostrandoConversas = true;
    [RelayCommand] private void MostrarFinalizadas() => MostrandoConversas = false;

    [RelayCommand]
    private async Task AbrirChatAsync(MatchDto match)
        => await Shell.Current.GoToAsync($"chat?idMatch={match.IdMatch}");

    // Mantidos para quando você quiser trazer de volta o fluxo de troca em andamento
    [RelayCommand]
    private async Task AceitarAsync(TrocaDto troca)
    {
        if (await _trocaService.ResponderAsync(troca.IdTroca, true)) await CarregarAsync();
    }

    [RelayCommand]
    private async Task RecusarAsync(TrocaDto troca)
    {
        if (await _trocaService.ResponderAsync(troca.IdTroca, false)) await CarregarAsync();
    }

    [RelayCommand]
    private async Task ConcluirAsync(TrocaDto troca)
    {
        if (await _trocaService.ConcluirAsync(troca.IdTroca)) await CarregarAsync();
    }
}