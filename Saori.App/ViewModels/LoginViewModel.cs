using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly AuthService _authService;

    public LoginViewModel(AuthService authService)
    {
        _authService = authService;
    }

    public string IconeGoogle => "google_icon.png";
    public string IconeApple => "apple_icon.png";
    public string IconeFacebook => "facebook_icon.png";

    [ObservableProperty]
    private string email = string.Empty;

    [ObservableProperty]
    private string senha = string.Empty;

    // Lembrar de mim
    [ObservableProperty]
    private bool lembrarDeMim;

    // Controle da visibilidade da senha
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IconeSenha))]
    private bool mostrarSenha;

    public string IconeSenha => MostrarSenha
        ? "olho_aberto.png"
        : "olho_fechado.png";

    [RelayCommand]
    private void AlternarSenha()
    {
        MostrarSenha = !MostrarSenha;
    }

    [RelayCommand]
    private async Task VoltarAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemErro))]
    private string mensagemErro = string.Empty;

    public bool TemErro =>
        !string.IsNullOrEmpty(MensagemErro);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeEnviar))]
    private bool carregando;

    public bool PodeEnviar => !Carregando;

    [RelayCommand]
    private async Task EntrarAsync()
    {
        MensagemErro = string.Empty;

        if (string.IsNullOrWhiteSpace(Email) ||
            string.IsNullOrWhiteSpace(Senha))
        {
            MensagemErro = "Preencha e-mail e senha.";
            return;
        }

        Carregando = true;

        try
        {
            var (sucesso, erro) =
                await _authService.LoginAsync(
                    Email,
                    Senha,
                    LembrarDeMim);

            if (!sucesso)
            {
                MensagemErro =
                    erro ?? "Erro ao fazer login.";

                return;
            }

            await Shell.Current.GoToAsync("//app/home");
        }
        catch (Exception)
        {
            MensagemErro =
                "Não foi possível conectar. Tente novamente.";
        }
        finally
        {
            Carregando = false;
        }
    }

    [RelayCommand]
    private async Task IrParaCadastroAsync()
    {
        await Shell.Current.GoToAsync("cadastro");
    }
}