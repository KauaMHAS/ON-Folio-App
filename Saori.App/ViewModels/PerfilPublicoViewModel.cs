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
    private readonly BloqueioService _bloqueioService;

    public PerfilPublicoViewModel(MatchService matchService, AuthService authService, BloqueioService bloqueioService)
    {
        _matchService = matchService;
        _authService = authService;
        _bloqueioService = bloqueioService;
    }

    // ===== Conquistas =====

    public ObservableCollection<ConquistaDto> Conquistas { get; } = new();

    [ObservableProperty] private string resumoConquistas = string.Empty;

    [RelayCommand]
    private Task VerConquistaAsync(ConquistaDto c) =>
        Shell.Current.DisplayAlert($"{c.Icone} {c.Titulo}", $"{c.Descricao}\n\n{c.TextoProgresso}", "OK");

    // ===== Menu ⋯ (bloquear / denunciar) =====

    [RelayCommand]
    private Task AbrirMenuAsync() =>
        AcoesUsuario.MostrarMenuAsync(_bloqueioService, IdLeitor, Nome, IdMatch == 0 ? null : IdMatch);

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

    // Estado da confirmação (tudo começa escondido)
    [ObservableProperty] private bool temMatch;
    [ObservableProperty] private string resumoTroca = string.Empty;
    [ObservableProperty] private bool podeConfirmar;
    [ObservableProperty] private bool outroJaConfirmou;
    [ObservableProperty] private bool aguardandoOutro;
    [ObservableProperty] private bool trocaConcluida;
    [ObservableProperty] private string textoOutroConfirmou = string.Empty;
    [ObservableProperty] private string textoAguardando = string.Empty;
    [ObservableProperty] private bool podeCancelarMatch;
    [ObservableProperty] private bool matchCancelado;
    [ObservableProperty] private string textoCancelado = string.Empty;

    [ObservableProperty] private string textoAvaliacao = string.Empty;

    private ConfirmacaoTrocaDto? _confirmacao;

    public ObservableCollection<LivroResumoDto> LivrosQuePossui { get; } = new();
    public ObservableCollection<InteresseResumoDto> LivrosQueProcura { get; } = new();

    private void AtualizarEstado(ConfirmacaoTrocaDto? c)
    {
        _confirmacao = c;

        TemMatch = c is not null;
        ResumoTroca = c is null ? string.Empty : $"{c.MeuLivro}  ↔  {c.LivroDele}";

        TrocaConcluida = c is { Concluida: true };
        PodeConfirmar = c is { Concluida: false, Cancelado: false, ConfirmouEu: false };
        OutroJaConfirmou = c is { Concluida: false, Cancelado: false, ConfirmouEu: false, ConfirmouOutro: true };
        AguardandoOutro = c is { Concluida: false, Cancelado: false, ConfirmouEu: true };

        // Só dá para cancelar enquanto a troca não foi concluída
        PodeCancelarMatch = c is { Concluida: false, Cancelado: false };
        MatchCancelado = c is { Cancelado: true };
        TextoCancelado = c is { CanceladoPorMim: true }
            ? "✕ Você cancelou esse match"
            : "✕ Você teve esse match cancelado";

        TextoOutroConfirmou = $"✓ {c?.OutroNome} já confirmou. Falta você!";
        TextoAguardando = $"⏳ {(c?.ConfirmouOutro == true ? "Finalizando..." : $"Aguardando {c?.OutroNome} confirmar...")}";

        System.Diagnostics.Debug.WriteLine(
            $"[CONFIRMACAO] match={IdMatch} dto={(c is null ? "null" : $"concluida={c.Concluida} eu={c.ConfirmouEu} outro={c.ConfirmouOutro}")}");
    }

    [RelayCommand]
    private async Task CarregarAsync()
    {
        AtualizarEstado(null); // começa limpo

        if (IdLeitor == 0) return;

        var p = await _matchService.ObterPerfilPublicoAsync(IdLeitor);
        if (p is null) return;

        Nome = p.Nome;
        Usuario = "@" + p.Nome.ToLower().Replace(" ", "");
        Bio = p.Bio;
        Online = p.Online;
        StatusPresenca = p.StatusPresenca;
        TextoAvaliacao = p.TextoAvaliacao;

        FotoPerfil = await _authService.BaixarImagemAsync(p.FotoUrl);
        BannerImagem = await _authService.BaixarImagemParaCacheAsync(p.BannerUrl);

        await Task.WhenAll(p.LivrosQuePossui.Select(async l =>
            l.Capa = await _authService.BaixarImagemAsync(l.FotoUrl)));

        LivrosQuePossui.Clear();
        foreach (var l in p.LivrosQuePossui) LivrosQuePossui.Add(l);

        LivrosQueProcura.Clear();
        foreach (var i in p.LivrosQueProcura) LivrosQueProcura.Add(i);

        if (IdMatch != 0)
            AtualizarEstado(await _matchService.ObterConfirmacaoAsync(IdMatch));

        var conquistas = await _bloqueioService.ConquistasAsync(IdLeitor);
        Conquistas.Clear();
        foreach (var c in conquistas) Conquistas.Add(c);
        ResumoConquistas = conquistas.Count == 0 ? string.Empty
            : $"{conquistas.Count(c => c.Conquistada)} de {conquistas.Count}";
    }

    [RelayCommand]
    private async Task ConfirmarTrocaAsync()
    {
        if (EnviandoConfirmacao || _confirmacao is null) return;

        var ok = await Shell.Current.DisplayAlert(
            "Confirmar troca",
            $"Você vai trocar \"{_confirmacao.MeuLivro}\" por \"{_confirmacao.LivroDele}\".\n\n" +
            $"A troca só é concluída quando {_confirmacao.OutroNome} também confirmar.",
            "Confirmar", "Cancelar");
        if (!ok) return;

        EnviandoConfirmacao = true;
        var (dados, erro) = await _matchService.ConfirmarTrocaAsync(IdMatch);
        EnviandoConfirmacao = false;

        if (dados is null)
        {
            await Shell.Current.DisplayAlert("Troca", erro ?? "Não foi possível confirmar.", "OK");
            AtualizarEstado(await _matchService.ObterConfirmacaoAsync(IdMatch));
            return;
        }

        AtualizarEstado(dados);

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

        AtualizarEstado(dados);
        MensagemStatus = "Você cancelou a sua confirmação.";
    }

    [RelayCommand]
    private async Task CancelarMatchAsync()
    {
        if (EnviandoConfirmacao || _confirmacao is null) return;

        var ok = await Shell.Current.DisplayAlert(
            "Cancelar match",
            $"Tem certeza que quer cancelar o match com {_confirmacao.OutroNome}?\n\n" +
            "A conversa será encerrada para vocês dois e isso não pode ser desfeito.",
            "Cancelar match", "Voltar");
        if (!ok) return;

        EnviandoConfirmacao = true;
        var (dados, erro) = await _matchService.CancelarMatchAsync(IdMatch);
        EnviandoConfirmacao = false;

        if (dados is null)
        {
            await Shell.Current.DisplayAlert("Cancelar match", erro ?? "Não foi possível cancelar o match.", "OK");
            AtualizarEstado(await _matchService.ObterConfirmacaoAsync(IdMatch));
            return;
        }

        AtualizarEstado(dados);
        MensagemStatus = string.Empty;

        await Shell.Current.DisplayAlert("Match cancelado",
            $"O match com {dados.OutroNome} foi cancelado.", "OK");

        // A conversa ficou bloqueada: volta para a lista de trocas
        await Shell.Current.GoToAsync("//app/trocas");
    }

    [RelayCommand]
    private async Task VerTrocasAsync() => await Shell.Current.GoToAsync("//app/trocas");
}