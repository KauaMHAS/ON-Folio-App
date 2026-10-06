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
    private readonly MatchService _matchService;
    private readonly InteresseService _interesseService;
    private readonly FotoPerfilService _fotoService;
    private readonly BannerPerfilService _bannerService;

    private string? _bannerUrlCarregada;

    public PerfilViewModel(AuthService authService, LivroService livroService, MatchService matchService,
        InteresseService interesseService, FotoPerfilService fotoService, BannerPerfilService bannerService)
    {
        _authService = authService;
        _livroService = livroService;
        _matchService = matchService;
        _interesseService = interesseService;
        _fotoService = fotoService;
        _bannerService = bannerService;
    }

    // Ícones: ajuste os nomes para os arquivos que você já tem em Resources/Images
    public string IconeConfiguracoes { get; } = "icone_configuracoes.png";
    public string IconeCamera { get; } = "icone_camera.png";
    public string IconeTrocas { get; } = "icone_trocas_roxo.png";
    public string IconeWishlist { get; } = "icone_wishlist.png";

    [ObservableProperty] private string nome = string.Empty;
    [ObservableProperty] private string usuario = string.Empty;
    [ObservableProperty] private ImageSource? fotoPerfil;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemBanner))]
    private ImageSource? bannerImagem;
    public bool TemBanner => BannerImagem is not null;

    [ObservableProperty] private bool carregandoBanner;

    [ObservableProperty] private int totalTrocas;
    [ObservableProperty] private int totalWishlist;

    public ObservableCollection<LivroDto> MeusLivros { get; } = new();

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
            FotoPerfil = await _authService.BaixarImagemAsync(perfil.FotoUrl);

            // Só baixa o banner de novo se a URL mudou (evita reiniciar o GIF à toa)
            if (perfil.BannerUrl != _bannerUrlCarregada)
            {
                BannerImagem = await _authService.BaixarImagemParaCacheAsync(perfil.BannerUrl);
                _bannerUrlCarregada = perfil.BannerUrl;
            }
        }

        MeusLivros.Clear();
        foreach (var l in livros
            .OrderBy(l => l.Situacao == "Trocado" ? 2 : l.Situacao == "EmTroca" ? 1 : 0)
            .Take(12))
            MeusLivros.Add(l);

        TotalTrocas = matches.Count(m => m.Concluida);
        TotalWishlist = wishlist.Count;
    }

    [RelayCommand]
    private async Task AlterarFotoAsync()
    {
        var (alterou, url, erro) = await _fotoService.EscolherEEnviarAsync();

        if (!string.IsNullOrEmpty(erro))
        {
            await Shell.Current.DisplayAlert("Foto de perfil", erro, "OK");
            return;
        }

        if (alterou) FotoPerfil = await _authService.BaixarImagemAsync(url);
    }

    [RelayCommand]
    private async Task AlterarBannerAsync()
    {
        if (CarregandoBanner) return;

        var escolha = await _bannerService.EscolherAsync(TemBanner);

        switch (escolha.Acao)
        {
            case BannerAcao.Erro:
                await Shell.Current.DisplayAlert("Banner", escolha.Erro, "OK");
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
                        await Shell.Current.DisplayAlert("Banner", "Não foi possível remover o banner.", "OK");
                    }
                }
                finally { CarregandoBanner = false; }
                return;

            case BannerAcao.Escolhido:
                CarregandoBanner = true;
                try
                {
                    var (sucesso, url, erro) = await _authService.AtualizarBannerAsync(escolha.Arquivo!);
                    if (!sucesso)
                    {
                        await Shell.Current.DisplayAlert("Banner", erro, "OK");
                        return;
                    }

                    // Mostra o arquivo local na hora, sem baixar de novo
                    BannerImagem = ImageSource.FromFile(escolha.Arquivo!.FullPath);
                    _bannerUrlCarregada = url;
                }
                finally { CarregandoBanner = false; }
                return;
        }
    }

    [RelayCommand] private async Task IrParaConfiguracoesAsync() => await Shell.Current.GoToAsync("configuracoes");
    [RelayCommand] private async Task IrParaEditarPerfilAsync() => await Shell.Current.GoToAsync("editar-perfil");
    [RelayCommand] private async Task IrParaCadastroLivroAsync() => await Shell.Current.GoToAsync("cadastro-livro");
    [RelayCommand] private async Task IrParaWishlistAsync() => await Shell.Current.GoToAsync("wishlist");
    [RelayCommand] private async Task IrParaLivrosAsync() => await Shell.Current.GoToAsync("//app/livros");
    [RelayCommand] private async Task IrParaTrocasAsync() => await Shell.Current.GoToAsync("//app/trocas");
}