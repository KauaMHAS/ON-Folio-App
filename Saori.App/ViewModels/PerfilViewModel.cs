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
    [ObservableProperty] private string? bio;
    [ObservableProperty] private string? fotoUrl;
    [ObservableProperty] private int pontos;
    [ObservableProperty] private bool carregando;
    [ObservableProperty] private string mensagemStatus = string.Empty;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var perfil = await _authService.ObterPerfilAsync();
        Carregando = false;

        if (perfil is null) return;
        Nome = perfil.Nome;
        Email = perfil.Email;
        Bio = perfil.Bio;
        FotoUrl = perfil.FotoUrl;
        Pontos = perfil.Pontos;
    }

    [RelayCommand]
    private async Task SalvarAsync()
    {
        Carregando = true;
        var sucesso = await _authService.AtualizarPerfilAsync(Nome, Bio);
        Carregando = false;
        MensagemStatus = sucesso ? "Perfil atualizado!" : "Não foi possível salvar.";
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        _authService.Logout();
        await Shell.Current.GoToAsync("//boasvindas");
    }
}