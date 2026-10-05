using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class DescobrirViewModel : ObservableObject
{
    private readonly DescobrirService _service;
    private readonly AuthService _authService;

    public DescobrirViewModel(DescobrirService service, AuthService authService)
    {
        _service = service;
        _authService = authService;
    }

    private readonly Stack<CardLivroDto> _historico = new();

    public ObservableCollection<CardLivroDto> Pilha { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemCard))]
    [NotifyPropertyChangedFor(nameof(PilhaVazia))]
    private CardLivroDto? cardAtual;

    public bool TemCard => CardAtual is not null;
    public bool PilhaVazia => CardAtual is null && !Carregando;

    [ObservableProperty] private bool carregando;

    [ObservableProperty] private bool mostrandoMatch;
    [ObservableProperty] private CurtirResponse? ultimoMatch;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var feed = await _service.ObterFeedAsync();

        // Baixa todas as capas em paralelo, pelo HttpClient do app
        await Task.WhenAll(feed.Select(async c => c.Capa = await _authService.BaixarImagemAsync(c.CapaUrl)));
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
            // Baixa as duas capas antes de abrir a tela "Deu Match!"
            var minha = _authService.BaixarImagemAsync(resposta.MinhaFotoLivroUrl);
            var dele = _authService.BaixarImagemAsync(resposta.FotoLivroDeleUrl);
            await Task.WhenAll(minha, dele);
            resposta.MinhaCapa = minha.Result;
            resposta.LivroDeleCapa = dele.Result;

            UltimoMatch = resposta;
            MostrandoMatch = true;
        }
    }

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
        // A curtida já foi registrada no servidor: isto é só uma volta visual.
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