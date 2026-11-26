using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class MeusChamadosViewModel : ObservableObject
{
    private readonly SuporteService _suporte;
    public MeusChamadosViewModel(SuporteService suporte) => _suporte = suporte;

    public ObservableCollection<ChamadoResumoDto> Chamados { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Vazio))]
    private bool carregando;

    public bool Vazio => !Carregando && Chamados.Count == 0;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = Chamados.Count == 0;
        var lista = await _suporte.ListarAsync();

        Chamados.Clear();
        foreach (var c in lista) Chamados.Add(c);

        Carregando = false;
        OnPropertyChanged(nameof(Vazio));
    }

    [RelayCommand]
    private Task AbrirAsync(ChamadoResumoDto chamado) =>
        Shell.Current.GoToAsync($"chamado?idChamado={chamado.IdChamado}");

    [RelayCommand] private Task NovoChamadoAsync() => Shell.Current.GoToAsync("novo-chamado");
    [RelayCommand] private Task VoltarAsync() => Shell.Current.GoToAsync("..");
}
