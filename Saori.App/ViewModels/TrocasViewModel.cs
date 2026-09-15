using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;
using System.Collections.ObjectModel;

namespace Saori.App.ViewModels;

public partial class TrocasViewModel : ObservableObject
{
    private readonly TrocaService _trocaService;
    public TrocasViewModel(TrocaService trocaService) => _trocaService = trocaService;

    private List<TrocaDto> _todas = new();
    private static readonly string[] EmAndamentoStatus = { "Agendada", "EmAndamento" };

    public ObservableCollection<TrocaDto> Trocas { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AbaAndamentoAtiva))]
    [NotifyPropertyChangedFor(nameof(AbaFinalizadasAtiva))]
    private bool mostrandoAndamento = true;

    public bool AbaAndamentoAtiva => MostrandoAndamento;
    public bool AbaFinalizadasAtiva => !MostrandoAndamento;

    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        _todas = await _trocaService.ListarAsync();
        Carregando = false;
        AplicarFiltro();
    }

    private void AplicarFiltro()
    {
        var filtradas = MostrandoAndamento
            ? _todas.Where(t => EmAndamentoStatus.Contains(t.Status)).ToList()
            : _todas.Where(t => !EmAndamentoStatus.Contains(t.Status)).ToList();

        Trocas.Clear();
        foreach (var t in filtradas) Trocas.Add(t);
    }

    [RelayCommand]
    private void MostrarAndamento() { MostrandoAndamento = true; AplicarFiltro(); }

    [RelayCommand]
    private void MostrarFinalizadas() { MostrandoAndamento = false; AplicarFiltro(); }

    [RelayCommand]
    private async Task AceitarAsync(TrocaDto troca)
    {
        var sucesso = await _trocaService.ResponderAsync(troca.IdTroca, true);
        if (sucesso) await CarregarAsync();
    }

    [RelayCommand]
    private async Task RecusarAsync(TrocaDto troca)
    {
        var sucesso = await _trocaService.ResponderAsync(troca.IdTroca, false);
        if (sucesso) await CarregarAsync();
    }

    [RelayCommand]
    private async Task ConcluirAsync(TrocaDto troca)
    {
        var sucesso = await _trocaService.ConcluirAsync(troca.IdTroca);
        if (sucesso) await CarregarAsync();
    }
}