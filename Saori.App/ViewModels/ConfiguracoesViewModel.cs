using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using Saori.App.Services;


namespace Saori.App.ViewModels;

public partial class ConfiguracoesViewModel : ObservableObject
{
    private readonly AuthService _authService;
    public ConfiguracoesViewModel(AuthService authService) => _authService = authService;

    [RelayCommand] private async Task IrParaEditarPerfilAsync() => await Shell.Current.GoToAsync("editar-perfil");
    [RelayCommand] private async Task IrParaAlterarSenhaAsync() => await Shell.Current.GoToAsync("alterar-senha");
    [RelayCommand] private async Task IrParaPreferenciasAsync() => await Shell.Current.GoToAsync("preferencias-literarias");
    [RelayCommand] private async Task IrParaWishlistAsync() => await Shell.Current.GoToAsync("wishlist");

    [RelayCommand]
    private async Task ExcluirContaAsync()
    {
        var confirmar = await Shell.Current.DisplayAlert(
            "Excluir conta",
            "Essa ação é permanente e vai apagar todos os seus livros, trocas e matches. Tem certeza?",
            "Excluir", "Cancelar");

        if (!confirmar) return;

        var sucesso = await _authService.ExcluirContaAsync();

        if (sucesso)
        {
            _authService.Logout();
            await Shell.Current.GoToAsync("//boasvindas");
        }
        else
        {
            await Shell.Current.DisplayAlert("Erro", "Não foi possível excluir a conta agora.", "OK");
        }
    }
}