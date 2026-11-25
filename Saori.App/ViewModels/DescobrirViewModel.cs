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
    private readonly LivroService _livroService;

    public DescobrirViewModel(DescobrirService service, AuthService authService, LivroService livroService)
    {
        _service = service;
        _authService = authService;
        _livroService = livroService;
    }

    private readonly Stack<CardLivroDto> _historico = new();

    public ObservableCollection<CardLivroDto> Pilha { get; } = new();
    public ObservableCollection<LivroDto> LivrosParaOferecer { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemCard))]
    [NotifyPropertyChangedFor(nameof(PilhaVazia))]
    private CardLivroDto? cardAtual;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PilhaVazia))]
    private bool carregando;

    // Não tem nenhum livro disponível: precisa cadastrar
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PilhaVazia))]
    [NotifyPropertyChangedFor(nameof(SelecionandoLivro))]
    private bool semLivros;

    // O livro que eu estou oferecendo nesta sessão de match
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemLivroSelecionado))]
    [NotifyPropertyChangedFor(nameof(SelecionandoLivro))]
    [NotifyPropertyChangedFor(nameof(PilhaVazia))]
    private LivroDto? livroSelecionado;

    public bool TemLivroSelecionado => LivroSelecionado is not null;
    public bool SelecionandoLivro => !SemLivros && LivroSelecionado is null;
    public bool TemCard => CardAtual is not null;
    public bool PilhaVazia => CardAtual is null && !Carregando && !SemLivros && LivroSelecionado is not null;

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

    // ===== Recusados =====

    public ObservableCollection<CardLivroDto> Recusados { get; } = new();

    [ObservableProperty] private bool mostrandoRecusados;
    [ObservableProperty] private bool carregandoRecusados;

    private bool _reconsiderou;

    // ===== Curtidos (♥) =====

    public ObservableCollection<CurtidoDto> Curtidos { get; } = new();

    [ObservableProperty] private bool mostrandoCurtidos;
    [ObservableProperty] private bool carregandoCurtidos;

    private bool _desfezLike;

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

    // ===== Escolha do livro =====

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;

        var meus = (await _livroService.ObterMeusLivrosAsync())
            .Where(l => l.StatusLivroId == "Disponivel")
            .ToList();

        LivrosParaOferecer.Clear();
        foreach (var l in meus) LivrosParaOferecer.Add(l);

        SemLivros = meus.Count == 0;

        // Se o livro escolhido saiu de circulação (por exemplo, foi trocado), volta a escolher
        if (LivroSelecionado is not null && !meus.Any(l => l.IdLivro == LivroSelecionado.IdLivro))
            LivroSelecionado = null;

        if (SemLivros || LivroSelecionado is null)
        {
            Pilha.Clear();
            CardAtual = null;
            Carregando = false;
            return;
        }

        await CarregarFeedAsync();
    }

    [RelayCommand]
    private async Task SelecionarLivroAsync(LivroDto livro)
    {
        Carregando = true;

        // Só depois de escolher, o livro passa a aparecer para as outras pessoas
        if (!await _livroService.OferecerAsync(livro.IdLivro))
        {
            Carregando = false;
            await Shell.Current.DisplayAlert("Match", "Não foi possível oferecer esse livro agora.", "OK");
            return;
        }

        LivroSelecionado = livro;
        _historico.Clear();
        await CarregarFeedAsync();
    }

    [RelayCommand]
    private void TrocarLivro()
    {
        LivroSelecionado = null;
        Pilha.Clear();
        CardAtual = null;
        _historico.Clear();
    }

    // ===== Feed =====

    private async Task CarregarFeedAsync()
    {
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
        if (CardAtual is null || LivroSelecionado is null) return;
        var card = CardAtual;
        _historico.Push(card);

        var resposta = await _service.CurtirAsync(card.IdLivro, "Like", LivroSelecionado.IdLivro);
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
        if (CardAtual is null || LivroSelecionado is null) return;
        var card = CardAtual;
        _historico.Push(card);

        await _service.CurtirAsync(card.IdLivro, "Pass", LivroSelecionado.IdLivro);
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

    public void ReiniciarSelecao()
    {
        LivroSelecionado = null;
        Pilha.Clear();
        CardAtual = null;
        _historico.Clear();
    }

    [RelayCommand]
    private async Task AbrirRecusadosAsync()
    {
        _reconsiderou = false;
        MostrandoRecusados = true;
        CarregandoRecusados = true;

        var lista = await _service.ObterRecusadosAsync();
        await Task.WhenAll(lista.Select(async c =>
            c.Capa = await _authService.BaixarImagemAsync(c.FotosUrls.FirstOrDefault())));

        Recusados.Clear();
        foreach (var c in lista) Recusados.Add(c);
        CarregandoRecusados = false;
    }

    [RelayCommand]
    private async Task ReconsiderarAsync(CardLivroDto livro)
    {
        if (!await _service.ReconsiderarAsync(livro.IdLivro)) return;

        Recusados.Remove(livro);
        _reconsiderou = true;
    }

    [RelayCommand]
    private async Task FecharRecusadosAsync()
    {
        MostrandoRecusados = false;

        // Se devolveu algum livro ao feed, recarrega para ele aparecer
        if (_reconsiderou && LivroSelecionado is not null)
        {
            Carregando = true;
            await CarregarFeedAsync();
        }
    }

    // ===== Curtidos (♥) =====

    [RelayCommand]
    private async Task AbrirCurtidosAsync()
    {
        _desfezLike = false;
        MostrandoCurtidos = true;
        await CarregarCurtidosAsync();
    }

    private async Task CarregarCurtidosAsync()
    {
        CarregandoCurtidos = true;
        Curtidos.Clear();

        var lista = await _service.ObterCurtidosAsync();
        await Task.WhenAll(lista.Select(async c =>
            c.Capa = await _authService.BaixarImagemAsync(c.FotosUrls.FirstOrDefault())));

        foreach (var c in lista) Curtidos.Add(c);
        CarregandoCurtidos = false;
    }

    [RelayCommand]
    private async Task DesfazerLikeAsync(CurtidoDto livro)
    {
        // Com match o botão nem aparece, mas a API também bloqueia
        if (livro.TemMatch) return;

        var confirmar = await Shell.Current.DisplayAlert(
            "Desfazer like",
            $"Tirar o like de \"{livro.Titulo}\"? O livro pode voltar a aparecer para você no Descobrir.",
            "Desfazer", "Cancelar");
        if (!confirmar) return;

        var erro = await _service.DesfazerLikeAsync(livro.IdLivro);
        if (erro is not null)
        {
            await Shell.Current.DisplayAlert("Desfazer like", erro, "OK");

            // Pode ter dado match nesse meio-tempo: recarrega para mostrar o estado certo
            await CarregarCurtidosAsync();
            return;
        }

        Curtidos.Remove(livro);
        _desfezLike = true;
    }

    [RelayCommand]
    private async Task FecharCurtidosAsync()
    {
        MostrandoCurtidos = false;

        // Se tirou algum like, recarrega o feed para o livro poder aparecer de novo
        if (_desfezLike && LivroSelecionado is not null)
        {
            Carregando = true;
            await CarregarFeedAsync();
        }
    }
}
