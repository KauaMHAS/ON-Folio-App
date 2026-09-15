using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class PontosTrocaViewModel : ObservableObject
{
    private readonly PontoTrocaService _service;
    public PontosTrocaViewModel(PontoTrocaService service) => _service = service;

    private List<PontoTrocaDto> _todos = new();

    public ObservableCollection<PontoTrocaDto> Pontos { get; } = new();
    public ObservableCollection<LivroResumoDto> LivrosDoPonto { get; } = new();

    [ObservableProperty] private bool carregando;
    [ObservableProperty] private PontoTrocaDto? pontoSelecionado;

    [ObservableProperty] private string textoBusca = string.Empty;
    partial void OnTextoBuscaChanged(string value) => AplicarFiltro();

    [ObservableProperty] private string filtroTipo = "Todos";

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        _todos = await _service.ListarPontosAsync();
        Carregando = false;
        AplicarFiltro();
    }

    [RelayCommand]
    private void FiltrarPorTipo(string tipo)
    {
        FiltroTipo = tipo;
        AplicarFiltro();
    }

    private void AplicarFiltro()
    {
        var query = _todos.AsEnumerable();

        if (FiltroTipo != "Todos")
        {
            var alvo = FiltroTipo.TrimEnd('s'); // "Escolas" -> "Escola", "Bibliotecas" -> "Biblioteca"
            query = query.Where(p => p.Tipo.Equals(alvo, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(TextoBusca))
        {
            query = query.Where(p =>
                p.Nome.Contains(TextoBusca, StringComparison.OrdinalIgnoreCase) ||
                p.Endereco.Contains(TextoBusca, StringComparison.OrdinalIgnoreCase));
        }

        Pontos.Clear();
        foreach (var p in query) Pontos.Add(p);
    }

    [RelayCommand]
    private async Task VerLivrosAsync(PontoTrocaDto ponto)
    {
        PontoSelecionado = ponto;
        var livros = await _service.ListarLivrosDoPontoAsync(ponto.IdPontoTroca);
        LivrosDoPonto.Clear();
        foreach (var l in livros) LivrosDoPonto.Add(l);
    }
}