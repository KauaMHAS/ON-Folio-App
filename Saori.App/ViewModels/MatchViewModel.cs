using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Models.MatchModels;
using Saori.App.Services;
using System.Collections.ObjectModel;

namespace Saori.App.ViewModels;

public partial class MatchViewModel : ObservableObject
{
    private readonly MatchService _matchService;
    public MatchViewModel(MatchService matchService) => _matchService = matchService;

    public ObservableCollection<MatchDto> Matches { get; } = new();

    [ObservableProperty] private bool carregando;
    [ObservableProperty] private string mensagemStatus = string.Empty;
    private readonly TrocaService _trocaService; // adicione no construtor também

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var lista = await _matchService.ListarAsync();
        Carregando = false;

        Matches.Clear();
        foreach (var item in lista) Matches.Add(item);
    }

    [RelayCommand]
    private async Task BuscarNovosAsync()
    {
        Carregando = true;
        var novos = await _matchService.BuscarNovosAsync();
        MensagemStatus = novos > 0
            ? $"{novos} novo(s) match(es) encontrado(s)!"
            : "Nenhum match novo por enquanto.";
        await CarregarAsync(); // já recarrega a lista (CarregarAsync seta Carregando=false no fim)
    }

    [RelayCommand]
    private async Task AceitarAsync(MatchDto match)
    {
        var sucesso = await _matchService.ResponderAsync(match.IdMatch, "Aceito");
        MensagemStatus = sucesso ? "Match aceito!" : "Não foi possível aceitar.";
        if (sucesso) await CarregarAsync();
    }

    [RelayCommand]
    private async Task RecusarAsync(MatchDto match)
    {
        var sucesso = await _matchService.ResponderAsync(match.IdMatch, "Recusado");
        MensagemStatus = sucesso ? "Match recusado." : "Não foi possível recusar.";
        if (sucesso) await CarregarAsync();
    }

    [RelayCommand]
    private async Task SolicitarTrocaAsync(MatchDto match)
    {
        var (sucesso, erro) = await _trocaService.SolicitarAsync(match.IdMatch);
        MensagemStatus = sucesso ? "Troca solicitada!" : (erro ?? "Erro ao solicitar troca.");
    }

    [RelayCommand]
    private async Task CancelarAsync(MatchDto match)
    {
        var sucesso = await _matchService.ResponderAsync(match.IdMatch, "Cancelado");
        MensagemStatus = sucesso ? "Match cancelado." : "Não foi possível cancelar.";
        if (sucesso) await CarregarAsync();
    }
}