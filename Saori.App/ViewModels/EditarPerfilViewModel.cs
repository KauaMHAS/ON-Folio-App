using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class EditarPerfilViewModel : ObservableObject
{
    public const int LimiteNome = 30;
    public const int LimiteBio = 150;

    private readonly AuthService _authService;
    public EditarPerfilViewModel(AuthService authService) => _authService = authService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NomeContador))]
    [NotifyPropertyChangedFor(nameof(PodeSalvar))]
    private string nome = string.Empty;

    [ObservableProperty] private string email = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BioContador))]
    private string? bio;

    // Estado onde mora: obrigatório para salvar (quem já tinha conta preenche aqui)
    public IReadOnlyList<EstadoItem> Estados => EstadoItem.Todos;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeSalvar))]
    private EstadoItem? estadoSelecionado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeSalvar))]
    [NotifyPropertyChangedFor(nameof(TextoBotaoSalvar))]
    private bool carregando;

    public string NomeContador => $"{Nome.Length}/{LimiteNome}";
    public string BioContador => $"{Bio?.Length ?? 0}/{LimiteBio}";
    public bool PodeSalvar => !Carregando && Nome.Trim().Length >= 3 && EstadoSelecionado is not null;
    public string TextoBotaoSalvar => Carregando ? "Salvando..." : "✓   Salvar alterações";

    [RelayCommand]
    private async Task CarregarAsync()
    {
        var perfil = await _authService.ObterPerfilAsync();
        if (perfil is null) return;

        Nome = perfil.Nome;
        Email = perfil.Email;
        Bio = perfil.Bio;
        EstadoSelecionado = EstadoItem.PorSigla(perfil.Estado);
    }

    [RelayCommand]
    private async Task SalvarAsync()
    {
        if (!PodeSalvar) return;

        Carregando = true;
        var sucesso = await _authService.AtualizarPerfilAsync(Nome.Trim(), Bio?.Trim(), EstadoSelecionado!.Sigla);
        Carregando = false;

        if (sucesso)
            await Shell.Current.GoToAsync("..");   // o Perfil recarrega ao reaparecer
        else
            await Shell.Current.DisplayAlert("Editar perfil", "Não foi possível salvar. Tente novamente.", "OK");
    }

    [RelayCommand]
    private async Task VoltarAsync() => await Shell.Current.GoToAsync("..");

    [RelayCommand]
    private async Task SairAsync()
    {
        var confirmar = await Shell.Current.DisplayAlert(
            "Sair da conta", "Tem certeza que deseja sair?", "Sair", "Cancelar");
        if (!confirmar) return;

        _authService.Logout();
        await Shell.Current.GoToAsync("//boas-vindas");
    }
}
