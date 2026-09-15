using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly AuthService _authService;
    private readonly LivroService _livroService;

    public HomeViewModel(AuthService authService, LivroService livroService)
    {
        _authService = authService;
        _livroService = livroService;
    }

    [ObservableProperty] private string nome = "Leitor";
    [ObservableProperty] private int pontos;

    [ObservableProperty] private string? fotoUrl;

    public ObservableCollection<LivroDto> MeusLivros { get; } = new();

    [RelayCommand]
    private async Task CarregarAsync()
    {
        var perfil = await _authService.ObterPerfilAsync();
        if (perfil is not null)
        {
            Nome = perfil.Nome;
            Pontos = perfil.Pontos;
            FotoUrl = perfil.FotoUrl;
        }

        var livros = await _livroService.ObterMeusLivrosAsync();
        MeusLivros.Clear();
        foreach (var l in livros) MeusLivros.Add(l);
    }

    [RelayCommand]
    private async Task IrParaCadastroLivroAsync() => await Shell.Current.GoToAsync("cadastro-livro");

    [RelayCommand]
    private async Task IrParaLivrosAsync() => await Shell.Current.GoToAsync("livros");

    [RelayCommand]
    private async Task IrParaWishlistAsync() => await Shell.Current.GoToAsync("wishlist");

    [RelayCommand]
    private async Task IrParaMatchAsync() => await Shell.Current.GoToAsync("match");

    [RelayCommand]
    private async Task IrParaTrocasAsync() => await Shell.Current.GoToAsync("trocas");

    [RelayCommand]
    private async Task IrParaPontosTrocaAsync() => await Shell.Current.GoToAsync("pontos-troca");

    [RelayCommand]
    private async Task IrParaPerfilAsync() => await Shell.Current.GoToAsync("perfil");
}