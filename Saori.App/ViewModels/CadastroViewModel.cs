using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class CadastroViewModel : ObservableObject
{
    private readonly AuthService _authService;
    public CadastroViewModel(AuthService authService) => _authService = authService;
    public string IconeGoogle => "google_icon.png";
    public string IconeApple => "apple_icon.png";
    public string IconeFacebook => "facebook_icon.png";

    [ObservableProperty] private string nome = string.Empty;
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string senha = string.Empty;
    [ObservableProperty] private string confirmarSenha = string.Empty;
    [ObservableProperty] private bool aceitaTermos;

    // Estado onde a pessoa mora (obrigatório): define quais pontos de troca ela vê
    public IReadOnlyList<EstadoItem> Estados => EstadoItem.Todos;
    [ObservableProperty] private EstadoItem? estadoSelecionado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IconeSenha))]
    private bool mostrarSenha;

    public string IconeSenha => MostrarSenha
        ? "olho_aberto.png"
        : "olho_fechado.png";


    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IconeConfirmarSenha))]
    private bool mostrarConfirmarSenha;

    public string IconeConfirmarSenha => MostrarConfirmarSenha
        ? "olho_aberto.png"
        : "olho_fechado.png";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemErro))]
    private string mensagemErro = string.Empty;
    public bool TemErro => !string.IsNullOrEmpty(MensagemErro);

    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private void AlternarSenha() => MostrarSenha = !MostrarSenha;

    [RelayCommand]
    private void AlternarConfirmarSenha() => MostrarConfirmarSenha = !MostrarConfirmarSenha;

    [RelayCommand]
    private async Task CriarContaAsync()
    {
        MensagemErro = string.Empty;

        if (Nome.Length < 3) { MensagemErro = "Nome deve ter no mínimo 3 caracteres."; return; }
        if (EstadoSelecionado is null) { MensagemErro = "Selecione o estado onde você mora."; return; }
        if (Senha.Length < 6) { MensagemErro = "Senha deve ter no mínimo 6 caracteres."; return; }
        if (Senha != ConfirmarSenha) { MensagemErro = "As senhas não coincidem."; return; }
        if (!AceitaTermos) { MensagemErro = "Você precisa aceitar os Termos de Uso para continuar."; return; }

        Carregando = true;
        var (sucesso, erro) = await _authService.CadastrarAsync(
            new CadastroRequest
            {
                Nome = Nome,
                Email = Email,
                Senha = Senha,
                Estado = EstadoSelecionado.Sigla
            });
        Carregando = false;

        if (!sucesso) { MensagemErro = erro ?? "Erro ao criar conta."; return; }

        await Shell.Current.GoToAsync("//login?cadastro=sucesso");
    }

    [RelayCommand]
    private async Task VoltarParaLoginAsync() => await Shell.Current.GoToAsync("//login");
}
