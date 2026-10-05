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
    private readonly AuthService _authService;

    public PerfilPublicoViewModel(MatchService matchService, AuthService authService)
    {
        _matchService = matchService;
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
    [ObservableProperty] private bool enviandoConfirmacao;

    // Estado da confirmação da troca
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemMatch))]
    [NotifyPropertyChangedFor(nameof(ResumoTroca))]
    [NotifyPropertyChangedFor(nameof(PodeConfirmar))]
    [NotifyPropertyChangedFor(nameof(OutroJaConfirmou))]
    [NotifyPropertyChangedFor(nameof(AguardandoOutro))]
    [NotifyPropertyChangedFor(nameof(TrocaConcluida))]
    [NotifyPropertyChangedFor(nameof(TextoOutroConfirmou))]
    [NotifyPropertyChangedFor(nameof(TextoAguardando))]
    private ConfirmacaoTrocaDto? confirmacao;

    public bool TemMatch => IdMatch != 0 && Confirmacao is not null;
    public string ResumoTroca => Confirmacao is null ? string.Empty : $"{Confirmacao.MeuLivro}  ↔  {Confirmacao.LivroDele}";
    public bool PodeConfirmar => Confirmacao is { Concluida: false, ConfirmouEu: false };
    public bool OutroJaConfirmou => Confirmacao is { Concluida: false, ConfirmouEu: false, ConfirmouOutro: true };
    public bool AguardandoOutro => Confirmacao is { Concluida: false, ConfirmouEu: true, ConfirmouOutro: false };
    public bool TrocaConcluida => Confirmacao is { Concluida: true };
    public string TextoOutroConfirmou => $"✓ {Confirmacao?.OutroNome} já confirmou. Falta você!";
    public string TextoAguardando => $"⏳ Aguardando {Confirmacao?.OutroNome} confirmar...";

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

        FotoPerfil = await _authService.BaixarImagemAsync(p.FotoUrl);
        BannerImagem = await _authService.BaixarImagemParaCacheAsync(p.BannerUrl);

        await Task.WhenAll(p.LivrosQuePossui.Select(async l =>
            l.Capa = await _authService.BaixarImagemAsync(l.FotoUrl)));

        LivrosQuePossui.Clear();
        foreach (var l in p.LivrosQuePossui) LivrosQuePossui.Add(l);

        LivrosQueProcura.Clear();
        foreach (var i in p.LivrosQueProcura) LivrosQueProcura.Add(i);

        if (IdMatch != 0)
            Confirmacao = await _matchService.ObterConfirmacaoAsync(IdMatch);
    }

    [RelayCommand]
    private async Task ConfirmarTrocaAsync()
    {
        if (EnviandoConfirmacao || Confirmacao is null) return;

        var ok = await Shell.Current.DisplayAlert(
            "Confirmar troca",
            $"Você vai trocar \"{Confirmacao.MeuLivro}\" por \"{Confirmacao.LivroDele}\".\n\n" +
            $"A troca só é concluída quando {Confirmacao.OutroNome} também confirmar.",
            "Confirmar", "Cancelar");
        if (!ok) return;

        EnviandoConfirmacao = true;
        var (dados, erro) = await _matchService.ConfirmarTrocaAsync(IdMatch);
        EnviandoConfirmacao = false;

        if (dados is null)
        {
            await Shell.Current.DisplayAlert("Troca", erro ?? "Não foi possível confirmar.", "OK");
            Confirmacao = await _matchService.ObterConfirmacaoAsync(IdMatch);
            return;
        }

        Confirmacao = dados;

        if (dados.Concluida)
        {
            await Shell.Current.DisplayAlert("Troca concluída! 🎉",
                "Vocês dois confirmaram. Veja os detalhes em Trocas > Finalizadas.", "Ver trocas");
            await Shell.Current.GoToAsync("//app/trocas");
        }
        else
        {
            MensagemStatus = $"Confirmação enviada. Falta {dados.OutroNome} confirmar.";
        }
    }

    [RelayCommand]
    private async Task RetirarConfirmacaoAsync()
    {
        if (EnviandoConfirmacao) return;

        EnviandoConfirmacao = true;
        var (dados, erro) = await _matchService.RetirarConfirmacaoAsync(IdMatch);
        EnviandoConfirmacao = false;

        if (dados is null)
        {
            await Shell.Current.DisplayAlert("Troca", erro ?? "Não foi possível cancelar.", "OK");
            return;
        }

        Confirmacao = dados;
        MensagemStatus = "Você cancelou a sua confirmação.";
    }

    [RelayCommand]
    private async Task VerTrocasAsync() => await Shell.Current.GoToAsync("//app/trocas");
}