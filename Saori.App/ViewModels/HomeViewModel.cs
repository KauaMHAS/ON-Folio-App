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

    private readonly NotificacaoService _notificacaoService;
    // no construtor, acrescente o parâmetro NotificacaoService notificacaoService
    // e a linha: _notificacaoService = notificacaoService;

    private IDispatcherTimer? _timerNotificacoes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemNaoLidas), nameof(TextoBadge))]
    private int naoLidas;

    public bool TemNaoLidas => NaoLidas > 0;
    public string TextoBadge => NaoLidas > 9 ? "9+" : NaoLidas.ToString();


    public HomeViewModel(AuthService authService, LivroService livroService, NotificacaoService notificacaoService)
    {
        _authService = authService;
        _livroService = livroService;
        _notificacaoService = notificacaoService;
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
    private async Task IrParaNotificacoesAsync() => await Shell.Current.GoToAsync("notificacoes");

    public async Task AtualizarNotificacoesAsync() =>
        NaoLidas = await _notificacaoService.ContarNaoLidasAsync();

    public void IniciarAtualizacaoNotificacoes()
    {
        PararAtualizacaoNotificacoes();
        _timerNotificacoes = Application.Current!.Dispatcher.CreateTimer();
        _timerNotificacoes.Interval = TimeSpan.FromSeconds(30);
        _timerNotificacoes.Tick += async (s, e) => await AtualizarNotificacoesAsync();
        _timerNotificacoes.Start();
    }

    public void PararAtualizacaoNotificacoes()
    {
        _timerNotificacoes?.Stop();
        _timerNotificacoes = null;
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