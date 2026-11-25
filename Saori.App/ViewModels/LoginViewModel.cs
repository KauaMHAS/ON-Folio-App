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

    // ===== Login com Google / Facebook =====

    [RelayCommand]
    private Task EntrarComGoogleAsync() => EntrarComProvedorAsync("google");

    [RelayCommand]
    private Task EntrarComFacebookAsync() => EntrarComProvedorAsync("facebook");

    private async Task EntrarComProvedorAsync(string provedor)
    {
        if (Carregando) return;

        MensagemErro = string.Empty;
        Carregando = true;

        try
        {
            var resultado = await _authService.EntrarComProvedorAsync(provedor, LembrarDeMim);

            if (resultado.Cancelado) return;

            if (!resultado.Sucesso)
            {
                MensagemErro = resultado.Erro ?? "Não foi possível entrar.";
                return;
            }

            await Shell.Current.GoToAsync("//app/home");

            // Conta criada agora (ou antiga sem estado): pede o estado para mostrar os pontos certos
            if (resultado.CompletarPerfil)
            {
                await Shell.Current.DisplayAlert(
                    resultado.ContaNova ? "Bem-vindo ao Saori!" : "Complete seu perfil",
                    "Escolha o estado onde você mora para ver os pontos de troca da sua região.",
                    "Continuar");

                await Shell.Current.GoToAsync("editar-perfil");
            }
        }
        catch (Exception)
        {
            MensagemErro = "Não foi possível conectar. Tente novamente.";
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