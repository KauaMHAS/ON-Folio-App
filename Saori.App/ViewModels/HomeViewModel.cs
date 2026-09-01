using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly AuthService _authService;
    public HomeViewModel(AuthService authService) => _authService = authService;

    [ObservableProperty] private string saudacaoUsuario = "Bem-vindo(a)!";

    [RelayCommand]
    private async Task CarregarAsync()
    {
        var perfil = await _authService.ObterPerfilAsync();
        if (perfil is not null)
            SaudacaoUsuario = $"Olá, {perfil.Nome}! 👋";
    }

    [RelayCommand]
    private async Task IrParaCadastroLivroAsync() => await Shell.Current.GoToAsync("cadastro-livro");

    [RelayCommand]
    private async Task IrParaWishlistAsync() => await Shell.Current.GoToAsync("wishlist");

    [RelayCommand]
    private async Task IrParaMatchAsync() => await Shell.Current.GoToAsync("match");

    [RelayCommand]
    private async Task IrParaPerfilAsync() => await Shell.Current.GoToAsync("perfil");

    [RelayCommand]
    private async Task IrParaPontosTrocaAsync() => await Shell.Current.GoToAsync("pontos-troca");

    [RelayCommand]
    private async Task IrParaTrocasAsync() => await Shell.Current.GoToAsync("trocas");
}