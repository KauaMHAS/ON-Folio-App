using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;



[QueryProperty(nameof(IdLeitor), "idLeitor")]
[QueryProperty(nameof(IdMatch), "idMatch")]
public partial class PerfilPublicoViewModel : ObservableObject
{
    private readonly MatchService _matchService;
    private readonly TrocaService _trocaService;
    private readonly AuthService _authService;

    public PerfilPublicoViewModel(MatchService matchService, TrocaService trocaService, AuthService authService)
    {
        _matchService = matchService;
        _trocaService = trocaService;
        _authService = authService;
    }

    [ObservableProperty] private int idLeitor;
    [ObservableProperty] private int idMatch;

    [ObservableProperty] private string nome = string.Empty;
    [ObservableProperty] private string usuario = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemBio))]
    private string? bio;
    public bool TemBio => !string.IsNullOrWhiteSpace(Bio);

    [ObservableProperty] private ImageSource? fotoPerfil;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemBanner))]
    private ImageSource? bannerImagem;
    public bool TemBanner => BannerImagem is not null;

    [ObservableProperty] private bool online;
    [ObservableProperty] private string statusPresenca = "Offline";

    [ObservableProperty] private string mensagemStatus = string.Empty;

    public ObservableCollection<LivroResumoDto> LivrosQuePossui { get; } = new();
    public ObservableCollection<InteresseResumoDto> LivrosQueProcura { get; } = new();

    [RelayCommand]
    private async Task CarregarAsync()
    {
        if (IdLeitor == 0) return;

        var p = await _matchService.ObterPerfilPublicoAsync(IdLeitor);
        if (p is null) return;

        Nome = p.Nome;
        Usuario = "@" + p.Nome.ToLower().Replace(" ", "");
        Bio = p.Bio;
        Online = p.Online;
        StatusPresenca = p.StatusPresenca;

        // Tudo baixado pelo HttpClient do app (evita o problema de certificado do Android)
        FotoPerfil = await _authService.BaixarImagemAsync(p.FotoUrl);
        BannerImagem = await _authService.BaixarImagemParaCacheAsync(p.BannerUrl);

        await Task.WhenAll(p.LivrosQuePossui.Select(async l =>
            l.Capa = await _authService.BaixarImagemAsync(l.FotoUrl)));

        LivrosQuePossui.Clear();
        foreach (var l in p.LivrosQuePossui) LivrosQuePossui.Add(l);

        LivrosQueProcura.Clear();
        foreach (var i in p.LivrosQueProcura) LivrosQueProcura.Add(i);
    }

    [RelayCommand]
    private async Task SolicitarTrocaAsync()
    {
        if (IdMatch == 0) { MensagemStatus = "Match não identificado."; return; }
        var (sucesso, erro) = await _trocaService.SolicitarAsync(IdMatch);
        MensagemStatus = sucesso ? "Solicitação de troca enviada!" : (erro ?? "Erro ao solicitar.");
    }
}