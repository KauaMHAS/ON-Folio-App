using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly AuthService _authService;
    private readonly LivroService _livroService;

    
    public HomeViewModel(AuthService authService, LivroService livroService)
    {
        _authService = authService;
        _livroService = livroService;
    }

    [ObservableProperty]
    private string nome = "Leitor";

    [ObservableProperty]
    private string? fotoUrl;


    // =========================
    // IMAGENS DA HOME
    // =========================

    [ObservableProperty]
    private string imagemLivros = "livros_roxos.png";

    [ObservableProperty]
    private string iconeMeusLivros = "icone_livros.png";

    [ObservableProperty]
    private string iconeWishlist = "icone_wishlist.png";

    [ObservableProperty]
    private string iconeMatch = "icone_match.png";

    [ObservableProperty]
    private string iconeTrocas = "icone_trocas.png";

    [ObservableProperty]
    private string iconePontosTroca = "icone_localizacao.png";

    [ObservableProperty]
    private string iconePerfil = "icone_perfil.png";

    [ObservableProperty]
    private string iconeNotificacao = "icone_notificacao.png";


    public ObservableCollection<LivroDto> MeusLivros { get; } = new();

    [ObservableProperty] private ImageSource? fotoPerfil;


    [RelayCommand]
    private async Task CarregarAsync()
    {
        var perfil = await _authService.ObterPerfilAsync();

        if (perfil is not null)
        {
            Nome = perfil.Nome;
            FotoUrl = perfil.FotoUrl;
            FotoPerfil = await _authService.BaixarImagemAsync(perfil.FotoUrl);
        }

        var livros = await _livroService.ObterMeusLivrosAsync();

        MeusLivros.Clear();

        foreach (var l in livros)
            MeusLivros.Add(l);
    }


    [RelayCommand]
    private async Task IrParaCadastroLivroAsync()
        => await Shell.Current.GoToAsync("cadastro-livro");

    [RelayCommand]
    private async Task IrParaLivrosAsync()
        => await Shell.Current.GoToAsync("//app/livros");

    [RelayCommand]
    private async Task IrParaWishlistAsync()
        => await Shell.Current.GoToAsync("wishlist");

    [RelayCommand] private async Task IrParaMatchAsync() 
        => await Shell.Current.GoToAsync("//app/descobrir");

    [RelayCommand]
    private async Task IrParaTrocasAsync()
        => await Shell.Current.GoToAsync("//app/trocas");

    [RelayCommand]
    private async Task IrParaPontosTrocaAsync()
        => await Shell.Current.GoToAsync("pontos-troca");

    [RelayCommand]
    private async Task IrParaPerfilAsync()
        => await Shell.Current.GoToAsync("//app/perfil");
}