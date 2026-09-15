using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;
using System.Collections.ObjectModel;

namespace Saori.App.ViewModels;

public partial class MatchViewModel : ObservableObject
{
    private readonly MatchService _matchService;
    public MatchViewModel(MatchService matchService) => _matchService = matchService;

    private List<MatchDto> _todos = new();

    public ObservableCollection<MatchDto> Matches { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AbaNovosAtiva))]
    [NotifyPropertyChangedFor(nameof(AbaTodosAtiva))]
    private bool mostrandoNovos = true;

    public bool AbaNovosAtiva => MostrandoNovos;
    public bool AbaTodosAtiva => !MostrandoNovos;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ListaVazia))]
    private bool carregando;

    public bool ListaVazia => Matches.Count == 0 && !Carregando;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        _todos = await _matchService.ListarAsync();
        Carregando = false;
        AplicarFiltro();
    }

    private void AplicarFiltro()
    {
        var filtrados = MostrandoNovos
            ? _todos.Where(m => !m.TemMensagens).ToList()
            : _todos;

        Matches.Clear();
        foreach (var m in filtrados) Matches.Add(m);
        OnPropertyChanged(nameof(ListaVazia));
    }

    [RelayCommand]
    private void MostrarNovos() { MostrandoNovos = true; AplicarFiltro(); }

    [RelayCommand]
    private void MostrarTodos() { MostrandoNovos = false; AplicarFiltro(); }

    [RelayCommand]
    private async Task AbrirChatAsync(MatchDto match)
        => await Shell.Current.GoToAsync($"chat?idMatch={match.IdMatch}");

    [RelayCommand]
    private async Task IrParaDescobrirAsync() => await Shell.Current.GoToAsync("//app/descobrir");
}