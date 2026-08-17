using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class CadastroViewModel : ObservableObject
{
    private readonly AuthService _authService;
    public CadastroViewModel(AuthService authService) => _authService = authService;

    [ObservableProperty] private string nome = string.Empty;
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string senha = string.Empty;
    [ObservableProperty] private string confirmarSenha = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemErro))]
    private string mensagemErro = string.Empty;
    public bool TemErro => !string.IsNullOrEmpty(MensagemErro);

    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private async Task CriarContaAsync()
    {
        MensagemErro = string.Empty;

        if (Nome.Length < 3) { MensagemErro = "Nome deve ter no mínimo 3 caracteres."; return; }
        if (Senha.Length < 6) { MensagemErro = "Senha deve ter no mínimo 6 caracteres."; return; }
        if (Senha != ConfirmarSenha) { MensagemErro = "As senhas não coincidem."; return; }

        Carregando = true;
        var (sucesso, erro) = await _authService.CadastrarAsync(
            new CadastroRequest { Nome = Nome, Email = Email, Senha = Senha });
        Carregando = false;

        if (!sucesso) { MensagemErro = erro ?? "Erro ao criar conta."; return; }

        await Shell.Current.GoToAsync("//login");
    }
}