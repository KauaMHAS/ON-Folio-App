using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;
using System.Collections.ObjectModel;

namespace Saori.App.ViewModels;

[QueryProperty(nameof(IdLeitor), "idLeitor")]
[QueryProperty(nameof(IdMatch), "idMatch")]
public partial class PerfilPublicoViewModel : ObservableObject
{
    private readonly MatchService _matchService;
    private readonly TrocaService _trocaService;

    public PerfilPublicoViewModel(MatchService matchService, TrocaService trocaService)
    {
        _matchService = matchService;
        _trocaService = trocaService;
    }

    [ObservableProperty] private int idLeitor;
    [ObservableProperty] private int idMatch;
    [ObservableProperty] private PerfilPublicoDto? perfil;
    [ObservableProperty] private bool carregando;
    [ObservableProperty] private string mensagemStatus = string.Empty;

    public ObservableCollection<LivroResumoDto> LivrosQuePossui { get; } = new();
    public ObservableCollection<InteresseResumoDto> LivrosQueProcura { get; } = new();

    [RelayCommand]
    private async Task CarregarAsync()
    {
        if (IdLeitor == 0) return;
        Carregando = true;
        Perfil = await _matchService.ObterPerfilPublicoAsync(IdLeitor);
        Carregando = false;

        LivrosQuePossui.Clear();
        LivrosQueProcura.Clear();
        if (Perfil is null) return;

        foreach (var l in Perfil.LivrosQuePossui) LivrosQuePossui.Add(l);
        foreach (var i in Perfil.LivrosQueProcura) LivrosQueProcura.Add(i);
    }

    [RelayCommand]
    private async Task SolicitarTrocaAsync()
    {
        if (IdMatch == 0) { MensagemStatus = "Match não identificado."; return; }
        var (sucesso, erro) = await _trocaService.SolicitarAsync(IdMatch);
        MensagemStatus = sucesso ? "Solicitação de troca enviada!" : (erro ?? "Erro ao solicitar.");
    }
}