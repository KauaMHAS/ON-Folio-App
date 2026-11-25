using System.Net.Mail;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class AlterarEmailViewModel : ObservableObject
{
    private readonly AuthService _authService;
    public AlterarEmailViewModel(AuthService authService) => _authService = authService;

    [ObservableProperty] private string emailAtual = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeSalvar))]
    private string novoEmail = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeSalvar))]
    private string confirmarEmail = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeSalvar))]
    private string senhaAtual = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemErro))]
    private string mensagemErro = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeSalvar))]
    [NotifyPropertyChangedFor(nameof(TextoBotao))]
    private bool carregando;

    public bool TemErro => !string.IsNullOrEmpty(MensagemErro);

    public bool PodeSalvar =>
        !Carregando &&
        !string.IsNullOrWhiteSpace(NovoEmail) &&
        !string.IsNullOrWhiteSpace(ConfirmarEmail) &&
        !string.IsNullOrEmpty(SenhaAtual);

    public string TextoBotao => Carregando ? "Salvando..." : "Salvar novo e-mail";

    [RelayCommand]
    private async Task CarregarAsync()
    {
        var perfil = await _authService.ObterPerfilAsync();
        if (perfil is not null)
            EmailAtual = perfil.Email;
    }

    [RelayCommand]
    private async Task SalvarAsync()
    {
        MensagemErro = string.Empty;

        var email = NovoEmail.Trim().ToLowerInvariant();
        var confirmacao = ConfirmarEmail.Trim().ToLowerInvariant();

        if (!MailAddress.TryCreate(email, out var endereco) || endereco.Address != email)
        {
            MensagemErro = "Digite um e-mail válido.";
            return;
        }

        if (email != confirmacao)
        {
            MensagemErro = "Os e-mails não coincidem.";
            return;
        }

        if (email == EmailAtual.Trim().ToLowerInvariant())
        {
            MensagemErro = "Esse já é o e-mail da sua conta.";
            return;
        }

        if (string.IsNullOrEmpty(SenhaAtual))
        {
            MensagemErro = "Digite sua senha atual para confirmar.";
            return;
        }

        Carregando = true;
        var (sucesso, erro) = await _authService.AlterarEmailAsync(email, SenhaAtual);
        Carregando = false;

        if (!sucesso)
        {
            MensagemErro = erro ?? "Não foi possível alterar o e-mail.";
            return;
        }

        SenhaAtual = string.Empty;

        await Shell.Current.DisplayAlert(
            "E-mail alterado",
            $"A partir de agora, use {email} para entrar no Saori.",
            "OK");

        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task VoltarAsync() => await Shell.Current.GoToAsync("..");
}
