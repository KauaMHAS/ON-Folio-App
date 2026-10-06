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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PilhaVazia))]
    private bool carregando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PilhaVazia))]
    private bool semLivros;

    public bool TemCard => CardAtual is not null;
    public bool PilhaVazia => CardAtual is null && !Carregando && !SemLivros;

    [ObservableProperty] private bool mostrandoMatch;
    [ObservableProperty] private CurtirResponse? ultimoMatch;

    // ===== Carrossel de imagens do card =====

    [ObservableProperty] private int indiceImagem;

    public ImageSource? ImagemAtual => CardAtual?.Imagens.ElementAtOrDefault(IndiceImagem);
    public int TotalImagens => CardAtual?.Imagens.Count ?? 0;
    public bool TemVariasImagens => TotalImagens > 1;
    public bool TemImagemAnterior => IndiceImagem > 0;
    public bool TemProximaImagem => IndiceImagem < TotalImagens - 1;
    public string ContadorImagens => $"{IndiceImagem + 1}/{TotalImagens}";

    partial void OnCardAtualChanged(CardLivroDto? value)
    {
        IndiceImagem = 0;
        NotificarImagem();
    }

    partial void OnIndiceImagemChanged(int value) => NotificarImagem();

    private void NotificarImagem()
    {
        OnPropertyChanged(nameof(ImagemAtual));
        OnPropertyChanged(nameof(TotalImagens));
        OnPropertyChanged(nameof(TemVariasImagens));
        OnPropertyChanged(nameof(TemImagemAnterior));
        OnPropertyChanged(nameof(TemProximaImagem));
        OnPropertyChanged(nameof(ContadorImagens));
    }

    [RelayCommand]
    private void ProximaImagem()
    {
        if (TemProximaImagem) IndiceImagem++;
    }

    [RelayCommand]
    private void ImagemAnterior()
    {
        if (TemImagemAnterior) IndiceImagem--;
    }

    // ===== Feed =====

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;

        // Sem livro cadastrado, não participa do Match
        SemLivros = !await _service.PodeParticiparAsync();
        if (SemLivros)
        {
            Pilha.Clear();
            CardAtual = null;
            Carregando = false;
            return;
        }

        var feed = await _service.ObterFeedAsync();

        // Baixa todas as fotos de cada livro pelo HttpClient do app, em paralelo
        await Task.WhenAll(feed.Select(async c =>
        {
            var baixadas = await Task.WhenAll(c.FotosUrls.Select(u => _authService.BaixarImagemAsync(u)));
            c.Imagens = baixadas.Where(i => i is not null).Select(i => i!).ToList();
        }));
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

    [RelayCommand]
    private async Task CadastrarLivroAsync() => await Shell.Current.GoToAsync("cadastro-livro");
}