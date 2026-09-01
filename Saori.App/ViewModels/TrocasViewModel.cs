using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Models.TrocaModels;
using Saori.App.Services;
using System.Collections.ObjectModel;

namespace Saori.App.ViewModels;

public partial class TrocasViewModel : ObservableObject
{
    private readonly TrocaService _trocaService;
    private readonly PontoTrocaService _pontoService;

    public TrocasViewModel(TrocaService trocaService, PontoTrocaService pontoService)
    {
        _trocaService = trocaService;
        _pontoService = pontoService;
    }

    public ObservableCollection<TrocaDto> Trocas { get; } = new();
    public ObservableCollection<PontoTrocaDto> PontosDisponiveis { get; } = new();

    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var lista = await _trocaService.ListarAsync();
        var pontos = await _pontoService.ListarPontosAsync();
        Carregando = false;

        Trocas.Clear();
        foreach (var item in lista) Trocas.Add(item);

        PontosDisponiveis.Clear();
        foreach (var p in pontos) PontosDisponiveis.Add(p);
    }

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

    // Chamado ao escolher um ponto no Picker de uma troca específica
    public async Task EscolherPontoAsync(TrocaDto troca, PontoTrocaDto ponto)
    {
        var sucesso = await _trocaService.EscolherPontoAsync(troca.IdTroca, ponto.IdPontoTroca);
        if (sucesso) await CarregarAsync();
    }
}