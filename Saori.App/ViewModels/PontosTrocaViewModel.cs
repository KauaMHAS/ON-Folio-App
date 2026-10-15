using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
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

    [ObservableProperty] private bool carregando;

    [ObservableProperty] private string textoBusca = string.Empty;
    partial void OnTextoBuscaChanged(string value) => AplicarFiltro();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FiltroTodosAtivo))]
    [NotifyPropertyChangedFor(nameof(FiltroEscolasAtivo))]
    [NotifyPropertyChangedFor(nameof(FiltroBibliotecasAtivo))]
    [NotifyPropertyChangedFor(nameof(FiltroOutrosAtivo))]
    private string filtroTipo = "Todos";

    public bool FiltroTodosAtivo => FiltroTipo == "Todos";
    public bool FiltroEscolasAtivo => FiltroTipo == "Escolas";
    public bool FiltroBibliotecasAtivo => FiltroTipo == "Bibliotecas";
    public bool FiltroOutrosAtivo => FiltroTipo == "Outros";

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

    // "Mário" e "mario" passam a ser a mesma coisa na busca
    private static string SemAcento(string texto)
    {
        var decomposto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in decomposto)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().ToLowerInvariant();
    }

    private void AplicarFiltro()
    {
        var query = _todos.AsEnumerable();

        query = FiltroTipo switch
        {
            "Escolas" => query.Where(p => p.Tipo.Equals("Escola", StringComparison.OrdinalIgnoreCase)),
            "Bibliotecas" => query.Where(p => p.Tipo.Equals("Biblioteca", StringComparison.OrdinalIgnoreCase)),
            "Outros" => query.Where(p => !p.Tipo.Equals("Escola", StringComparison.OrdinalIgnoreCase)
                                      && !p.Tipo.Equals("Biblioteca", StringComparison.OrdinalIgnoreCase)),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(TextoBusca))
        {
            var busca = SemAcento(TextoBusca.Trim());
            query = query.Where(p => SemAcento(p.Nome).Contains(busca) || SemAcento(p.Endereco).Contains(busca));
        }

        Pontos.Clear();
        foreach (var p in query) Pontos.Add(p);
    }

    [RelayCommand]
    private async Task VoltarAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}