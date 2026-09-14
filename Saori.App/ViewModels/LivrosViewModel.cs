using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class LivrosViewModel : ObservableObject
{
    private readonly LivroService _livroService;
    public LivrosViewModel(LivroService livroService) => _livroService = livroService;

    public ObservableCollection<LivroDto> Livros { get; } = new();

    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var lista = await _livroService.ObterMeusLivrosAsync();
        Carregando = false;

        Livros.Clear();
        foreach (var l in lista) Livros.Add(l);
    }

    [RelayCommand]
    private async Task AdicionarAsync() => await Shell.Current.GoToAsync("cadastro-livro");
}