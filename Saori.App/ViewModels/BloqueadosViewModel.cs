using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

/// <summary>Configurações > Usuários bloqueados.</summary>
public partial class BloqueadosViewModel : ObservableObject
{
    private readonly BloqueioService _servico;
    private readonly AuthService _authService;

    public BloqueadosViewModel(BloqueioService servico, AuthService authService)
    {
        _servico = servico;
        _authService = authService;
    }

    public ObservableCollection<UsuarioBloqueadoDto> Bloqueados { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Vazio))]
    private bool carregando;

    public bool Vazio => !Carregando && Bloqueados.Count == 0;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var lista = await _servico.ListarAsync();
        await Task.WhenAll(lista.Select(async b => b.Foto = await _authService.BaixarImagemAsync(b.FotoUrl)));

        Bloqueados.Clear();
        foreach (var b in lista) Bloqueados.Add(b);
        Carregando = false;
        OnPropertyChanged(nameof(Vazio));
    }

    [RelayCommand]
    private async Task DesbloquearAsync(UsuarioBloqueadoDto usuario)
    {
        var ok = await Shell.Current.DisplayAlert($"Desbloquear {usuario.Nome}?",
            "Os livros dessa pessoa podem voltar a aparecer no seu Match.", "Desbloquear", "Voltar");
        if (!ok) return;

        var erro = await _servico.DesbloquearAsync(usuario.IdLeitor);
        if (erro is not null)
        {
            await Shell.Current.DisplayAlert("Desbloquear", erro, "OK");
            return;
        }

        Bloqueados.Remove(usuario);
        OnPropertyChanged(nameof(Vazio));
    }

    [RelayCommand] private Task VoltarAsync() => Shell.Current.GoToAsync("..");
}
