using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class DescobrirViewModel : ObservableObject
{
    private readonly DescobrirService _service;
    public DescobrirViewModel(DescobrirService service) => _service = service;

    private readonly Stack<CardLivroDto> _historico = new();

    public ObservableCollection<CardLivroDto> Pilha { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemCard))]
    [NotifyPropertyChangedFor(nameof(PilhaVazia))]
    private CardLivroDto? cardAtual;

    public bool TemCard => CardAtual is not null;
    public bool PilhaVazia => CardAtual is null && !Carregando;

    [ObservableProperty] private bool carregando;

    // Estado da tela "Deu Match!"
    [ObservableProperty] private bool mostrandoMatch;
    [ObservableProperty] private CurtirResponse? ultimoMatch;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var feed = await _service.ObterFeedAsync();
        Carregando = false;

        Pilha.Clear();
        foreach (var c in feed) Pilha.Add(c);
        ProximoCard();
    }

    private void ProximoCard()
    {
        if (Pilha.Count == 0) { CardAtual = null; return; }
        CardAtual = Pilha[0];
        Pilha.RemoveAt(0);
    }

    [RelayCommand]
    private async Task CurtirAsync()
    {
        if (CardAtual is null) return;
        var card = CardAtual;
        _historico.Push(card);

        var resposta = await _service.CurtirAsync(card.IdLivro, "Like");
        ProximoCard();

        if (resposta?.DeuMatch == true)
        {
            UltimoMatch = resposta;
            MostrandoMatch = true;
        }
    }

    [RelayCommand]
    private async Task IrParaMatchesAsync() => await Shell.Current.GoToAsync("match");

    [RelayCommand]
    private async Task PassarAsync()
    {
        if (CardAtual is null) return;
        var card = CardAtual;
        _historico.Push(card);

        await _service.CurtirAsync(card.IdLivro, "Pass");
        ProximoCard();
    }

    [RelayCommand]
    private void Voltar()
    {
        if (_historico.Count == 0) return;
        var anterior = _historico.Pop();
        if (CardAtual is not null) Pilha.Insert(0, CardAtual);
        CardAtual = anterior;
        // Nota: a curtida já foi registrada no servidor — isso é só uma volta visual.
    }

    [RelayCommand]
    private async Task ConversarAsync()
    {
        var id = UltimoMatch?.IdMatch;
        MostrandoMatch = false;
        if (id is not null) await Shell.Current.GoToAsync($"chat?idMatch={id}");
    }

    [RelayCommand]
    private void FecharMatch() => MostrandoMatch = false;


}