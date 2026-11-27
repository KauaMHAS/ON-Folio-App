using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;
using System.Collections.ObjectModel;

namespace Saori.App.ViewModels;

public partial class PerfilViewModel : ObservableObject
{
    private readonly AuthService _authService;
    private readonly LivroService _livroService;
    private readonly MatchService _matchService;
    private readonly InteresseService _interesseService;
    private readonly FotoPerfilService _fotoService;
    private readonly BannerPerfilService _bannerService;
    private readonly BloqueioService _bloqueioService;

    private string? _bannerUrlCarregada;

    public PerfilViewModel(
        AuthService authService,
        LivroService livroService,
        MatchService matchService,
        InteresseService interesseService,
        FotoPerfilService fotoService,
        BannerPerfilService bannerService,
        BloqueioService bloqueioService)
    {
        _bloqueioService = bloqueioService;
        _authService = authService;
        _livroService = livroService;
        _matchService = matchService;
        _interesseService = interesseService;
        _fotoService = fotoService;
        _bannerService = bannerService;
    }


    // Ícones
    public string IconeConfiguracoes { get; } = "icone_configuracoes.png";
    public string IconeCamera { get; } = "icone_camera.png";
    public string IconeTrocas { get; } = "icone_trocas_roxo.png";
    public string IconeWishlist { get; } = "icone_wishlist.png";
    public string IconePincel { get; } = "pincel.png";

    // =================================
    // PERFIL
    // =================================

    [ObservableProperty]
    private string nome = string.Empty;

    [ObservableProperty]
    private string usuario = string.Empty;


    // =================================
    // BIO
    // =================================

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemBio))]
    private string? bio;

    public bool TemBio => !string.IsNullOrWhiteSpace(Bio);

    [ObservableProperty] private string textoAvaliacao = string.Empty;


    // =================================
    // FOTO
    // =================================

    [ObservableProperty]
    private ImageSource? fotoPerfil;


    // =================================
    // BANNER
    // =================================

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemBanner))]
    private ImageSource? bannerImagem;

    public bool TemBanner => BannerImagem is not null;

    [ObservableProperty]
    private bool carregandoBanner;


    // =================================
    // CONTADORES
    // =================================

    [ObservableProperty]
    private int totalTrocas;

    [ObservableProperty]
    private int totalWishlist;


    // =================================
    // LIVROS
    // =================================

    public ObservableCollection<LivroDto> MeusLivros { get; } = new();


    // =================================
    // CONQUISTAS
    // =================================

    public ObservableCollection<ConquistaDto> Conquistas { get; } = new();

    [ObservableProperty]
    private string resumoConquistas = string.Empty;

    [RelayCommand]
    private Task VerConquistaAsync(ConquistaDto c) =>
        Shell.Current.DisplayAlert($"{c.Icone} {c.Titulo}", $"{c.Descricao}\n\n{c.TextoProgresso}", "OK");


    // =================================
    // CARREGAR PERFIL
    // =================================

    [RelayCommand]
    private async Task CarregarAsync()
    {
        var perfil = await _authService.ObterPerfilAsync();
        var livros = await _livroService.ObterMeusLivrosAsync();
        var matches = await _matchService.ListarAsync();
        var wishlist = await _interesseService.ListarAsync();

        if (perfil is not null)
        {
            Nome = perfil.Nome;
            Usuario = "@" + perfil.Nome.ToLower().Replace(" ", "");

            // Bio do usuário logado
            Bio = perfil.Bio;

            // Foto de perfil
            FotoPerfil = await _authService.BaixarImagemAsync(
                perfil.FotoUrl);

            TextoAvaliacao = perfil.TextoAvaliacao;


            // Banner
            // Só baixa novamente se a URL mudou.
            if (perfil.BannerUrl != _bannerUrlCarregada)
            {
                BannerImagem = await _authService
                    .BaixarImagemParaCacheAsync(perfil.BannerUrl);

                _bannerUrlCarregada = perfil.BannerUrl;
            }
        }


        // =================================
        // LIVROS
        // =================================

        MeusLivros.Clear();

        foreach (var l in livros
            .OrderBy(l =>
                l.Situacao == "Trocado"
                    ? 2
                    : l.Situacao == "EmTroca"
                        ? 1
                        : 0)
            .Take(12))
        {
            MeusLivros.Add(l);
        }


        // =================================
        // RESUMO
        // =================================

        TotalTrocas = matches.Count(m => m.Concluida);
        TotalWishlist = wishlist.Count;


        // =================================
        // CONQUISTAS
        // =================================

        if (perfil is not null)
        {
            var conquistas = await _bloqueioService.ConquistasAsync(perfil.IdLeitor);
            Conquistas.Clear();
            foreach (var c in conquistas) Conquistas.Add(c);
            ResumoConquistas = conquistas.Count == 0 ? string.Empty
                : $"{conquistas.Count(c => c.Conquistada)} de {conquistas.Count}";
        }
    }


    // =================================
    // ALTERAR FOTO
    // =================================

    [RelayCommand]
    private async Task AlterarFotoAsync()
    {
        var (alterou, url, erro) =
            await _fotoService.EscolherEEnviarAsync();

        if (!string.IsNullOrEmpty(erro))
        {
            await Shell.Current.DisplayAlert(
                "Foto de perfil",
                erro,
                "OK");

            return;
        }

        if (alterou)
        {
            FotoPerfil = await _authService
                .BaixarImagemAsync(url);
        }
    }


    // =================================
    // ALTERAR BANNER
    // =================================

    [RelayCommand]
    private async Task AlterarBannerAsync()
    {
        if (CarregandoBanner)
            return;

        var escolha =
            await _bannerService.EscolherAsync(TemBanner);

        switch (escolha.Acao)
        {
            case BannerAcao.Erro:

                await Shell.Current.DisplayAlert(
                    "Banner",
                    escolha.Erro,
                    "OK");

                return;


            case BannerAcao.Remover:

                CarregandoBanner = true;

                try
                {
                    if (await _authService.RemoverBannerAsync())
                    {
                        BannerImagem = null;
                        _bannerUrlCarregada = null;
                    }
                    else
                    {
                        await Shell.Current.DisplayAlert(
                            "Banner",
                            "Não foi possível remover o banner.",
                            "OK");
                    }
                }
                finally
                {
                    CarregandoBanner = false;
                }

                return;


            case BannerAcao.Escolhido:

                CarregandoBanner = true;

                try
                {
                    var (sucesso, url, erro) =
                        await _authService.AtualizarBannerAsync(
                            escolha.Arquivo!);

                    if (!sucesso)
                    {
                        await Shell.Current.DisplayAlert(
                            "Banner",
                            erro,
                            "OK");

                        return;
                    }

                    // Mostra o arquivo local imediatamente
                    BannerImagem = ImageSource.FromFile(
                        escolha.Arquivo!.FullPath);

                    _bannerUrlCarregada = url;
                }
                finally
                {
                    CarregandoBanner = false;
                }

                return;
        }
    }


    // =================================
    // NAVEGAÇÃO
    // =================================

    [RelayCommand]
    private async Task IrParaConfiguracoesAsync()
        => await Shell.Current.GoToAsync("configuracoes");

    [RelayCommand]
    private async Task IrParaEditarPerfilAsync()
        => await Shell.Current.GoToAsync("editar-perfil");

    [RelayCommand]
    private async Task IrParaCadastroLivroAsync()
        => await Shell.Current.GoToAsync("cadastro-livro");

    [RelayCommand]
    private async Task IrParaWishlistAsync()
        => await Shell.Current.GoToAsync("wishlist");

    [RelayCommand]
    private async Task IrParaLivrosAsync()
        => await Shell.Current.GoToAsync("//app/livros");

    [RelayCommand]
    private async Task IrParaTrocasAsync()
        => await Shell.Current.GoToAsync("//app/trocas");
}