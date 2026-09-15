using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly AuthService _authService;
    public LoginViewModel(AuthService authService) => _authService = authService;

    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string senha = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemErro))]
    private string mensagemErro = string.Empty;
    public bool TemErro => !string.IsNullOrEmpty(MensagemErro);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeEnviar))]
    private bool carregando;
    public bool PodeEnviar => !Carregando;

    [RelayCommand]
    private async Task EntrarAsync()
    {
        MensagemErro = string.Empty;

        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Senha))
        {
            MensagemErro = "Preencha e-mail e senha.";
            return;
        }

        Carregando = true;
        var (sucesso, erro) = await _authService.LoginAsync(Email, Senha);
        Carregando = false;

        if (!sucesso) { MensagemErro = erro ?? "Erro ao fazer login."; return; }

        await Shell.Current.GoToAsync("//app/home");
    } 

    [RelayCommand]
    private async Task IrParaCadastroAsync() => await Shell.Current.GoToAsync("cadastro");
}