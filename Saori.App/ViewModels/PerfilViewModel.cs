using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class PerfilViewModel : ObservableObject
{
    private readonly AuthService _authService;
    public PerfilViewModel(AuthService authService) => _authService = authService;

    [ObservableProperty] private string nome = string.Empty;
    [ObservableProperty] private string email = string.Empty;


    [ObservableProperty] private int pontos;
    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var perfil = await _authService.ObterPerfilAsync();
        Carregando = false;

        if (perfil is null) return;
        Nome = perfil.Nome;
        Email = perfil.Email;
        Pontos = perfil.Pontos;
    }

    [RelayCommand]
    private async Task IrParaCadastroLivroAsync() => await Shell.Current.GoToAsync("cadastro-livro");


    [RelayCommand]
    private async Task IrParaWishlistAsync() => await Shell.Current.GoToAsync("wishlist");

    [RelayCommand]
    private async Task IrParaMatchAsync() => await Shell.Current.GoToAsync("match");



    [RelayCommand]
    private async Task SalvarAsync()
    {
        Carregando = true;
        await _authService.AtualizarPerfilAsync(Nome);
        Carregando = false;
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        _authService.Logout();
        await Shell.Current.GoToAsync("//login");
    }


}