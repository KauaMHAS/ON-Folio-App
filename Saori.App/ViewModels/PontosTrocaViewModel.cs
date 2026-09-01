using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Models.PontoTrocaModels;
using Saori.App.Services;
using System.Collections.ObjectModel;

namespace Saori.App.ViewModels;

public partial class PontosTrocaViewModel : ObservableObject
{
    private readonly PontoTrocaService _service;
    public PontosTrocaViewModel(PontoTrocaService service) => _service = service;

    public ObservableCollection<PontoTrocaDto> Pontos { get; } = new();

    [ObservableProperty] private bool carregando;
    [ObservableProperty] private PontoTrocaDto? pontoSelecionado;
    public ObservableCollection<LivroResumoDto> LivrosDoPonto { get; } = new();

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var lista = await _service.ListarPontosAsync();
        Carregando = false;

        Pontos.Clear();
        foreach (var item in lista) Pontos.Add(item);
    }

    [RelayCommand]
    private async Task VerLivrosAsync(PontoTrocaDto ponto)
    {
        PontoSelecionado = ponto;
        Carregando = true;
        var livros = await _service.ListarLivrosDoPontoAsync(ponto.IdPontoTroca);
        Carregando = false;

        LivrosDoPonto.Clear();
        foreach (var l in livros) LivrosDoPonto.Add(l);
    }
}