using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class AlterarSenhaViewModel : ObservableObject
{
    private readonly AuthService _authService;
    public AlterarSenhaViewModel(AuthService authService) => _authService = authService;

    [ObservableProperty] private string senhaAtual = string.Empty;
    [ObservableProperty] private string novaSenha = string.Empty;
    [ObservableProperty] private string confirmarNovaSenha = string.Empty;
    [ObservableProperty] private string mensagem = string.Empty;
    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private async Task SalvarAsync()
    {
        Mensagem = string.Empty;

        if (NovaSenha.Length < 6) { Mensagem = "A nova senha deve ter no mínimo 6 caracteres."; return; }
        if (NovaSenha != ConfirmarNovaSenha) { Mensagem = "As senhas não coincidem."; return; }

        Carregando = true;
        var (sucesso, erro) = await _authService.AlterarSenhaAsync(SenhaAtual, NovaSenha);
        Carregando = false;

        Mensagem = sucesso ? "Senha alterada com sucesso!" : (erro ?? "Erro ao alterar senha.");
        if (sucesso) { SenhaAtual = ""; NovaSenha = ""; ConfirmarNovaSenha = ""; }
    }

    [RelayCommand]
    private async Task VoltarAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}