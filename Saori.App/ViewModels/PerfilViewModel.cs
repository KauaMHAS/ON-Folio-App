using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class PerfilViewModel : ObservableObject
{
    private readonly AuthService _authService;
    private readonly LivroService _livroService;
    private readonly TrocaService _trocaService;
    private readonly InteresseService _interesseService;

    public PerfilViewModel(AuthService authService, LivroService livroService,
        TrocaService trocaService, InteresseService interesseService)
    {
        _authService = authService;
        _livroService = livroService;
        _trocaService = trocaService;
        _interesseService = interesseService;
    }

    [ObservableProperty] private string nome = string.Empty;
    [ObservableProperty] private string usuario = string.Empty;
    [ObservableProperty] private string? bio;
    [ObservableProperty] private string? fotoUrl;

    [ObservableProperty] private int totalLivros;
    [ObservableProperty] private int totalTrocas;
    [ObservableProperty] private int totalWishlist;
    [ObservableProperty] private int pontos;

    [ObservableProperty] private bool carregando;

    public ObservableCollection<LivroDto> MeusLivros { get; } = new();
    public ObservableCollection<InteresseDto> MinhaWishlist { get; } = new();

    [ObservableProperty] private int wishlistExtra;
    [ObservableProperty] private bool temWishlistExtra;

    [RelayCommand]
    private async Task IrParaEditarPerfilAsync() => await Shell.Current.GoToAsync("configuracoes");


    [RelayCommand]
    private async Task IrParaLivrosAsync() => await Shell.Current.GoToAsync("livros");

    [RelayCommand]
    private async Task IrParaWishlistAsync() => await Shell.Current.GoToAsync("wishlist");

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;

        var perfil = await _authService.ObterPerfilAsync();
        var livros = await _livroService.ObterMeusLivrosAsync();
        var trocas = await _trocaService.ListarAsync();
        var wishlist = await _interesseService.ListarAsync();

        Carregando = false;

        if (perfil is not null)
        {
            Nome = perfil.Nome;
            Bio = perfil.Bio;
            FotoUrl = perfil.FotoUrl;
            Pontos = perfil.Pontos;
            Usuario = "@" + Nome.ToLower().Replace(" ", "");
        }

        TotalLivros = livros.Count;
        MeusLivros.Clear();
        foreach (var l in livros.Take(6)) MeusLivros.Add(l);

        TotalTrocas = trocas.Count;

        TotalWishlist = wishlist.Count;
        MinhaWishlist.Clear();
        foreach (var i in wishlist.Take(3)) MinhaWishlist.Add(i);

        WishlistExtra = Math.Max(0, wishlist.Count - 3);
        TemWishlistExtra = WishlistExtra > 0;
    }




}