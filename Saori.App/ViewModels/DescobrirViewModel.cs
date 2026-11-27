using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Logica;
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
    // Setas e indicadores só aparecem com 2 fotos ou mais (regras em Logica/MatchLogica.cs)

    private readonly CarrosselFotos _fotos = new();

    [ObservableProperty] private int indiceImagem;

    public ImageSource? ImagemAtual => CardAtual?.Imagens.ElementAtOrDefault(_fotos.Indice);
    public bool SemImagem => ImagemAtual is null;
    public int TotalImagens => _fotos.Total;
    public bool TemVariasImagens => _fotos.TemVarias;
    public bool TemImagemAnterior => _fotos.TemAnterior;
    public bool TemProximaImagem => _fotos.TemProxima;
    public string ContadorImagens => $"{_fotos.Indice + 1}/{_fotos.Total}";
    public IReadOnlyList<bool> IndicadoresFotos => _fotos.Indicadores;

    // ===== Próximo livro (card de trás) =====
    // Mostra o próximo livro real da fila atrás do atual. Só é atualizado DEPOIS que a
    // capa da frente terminou de aparecer (o CartaoArrastavel chama SincronizarCardDeTras),
    // para a troca acontecer sem piscar.

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemCardDeTras))]
    [NotifyPropertyChangedFor(nameof(ImagemDeTras))]
    [NotifyPropertyChangedFor(nameof(SemImagemDeTras))]
    [NotifyPropertyChangedFor(nameof(IndicadoresDeTras))]
    [NotifyPropertyChangedFor(nameof(TemVariasImagensDeTras))]
    private CardLivroDto? cardDeTras;

    public bool TemCardDeTras => CardDeTras is not null;
    public ImageSource? ImagemDeTras => CardDeTras?.Imagens.FirstOrDefault();
    public bool SemImagemDeTras => ImagemDeTras is null;
    public bool TemVariasImagensDeTras => (CardDeTras?.Imagens.Count ?? 0) > 1;
    public IReadOnlyList<bool> IndicadoresDeTras =>
        TemVariasImagensDeTras ? CardDeTras!.Imagens.Select((_, i) => i == 0).ToList() : Array.Empty<bool>();

    [RelayCommand]
    private void SincronizarCardDeTras() => CardDeTras = Pilha.FirstOrDefault();

    // ===== Curtir / pular: cada livro é registrado uma vez só =====
    // (gesto, botão e toque duplo passam pelo mesmo AvaliarAsync)

    private readonly RegistroAvaliacoes _registro = new();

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

    // Livro novo (ou voltou um livro): sempre começa pela primeira foto
    partial void OnCardAtualChanged(CardLivroDto? value)
    {
        _fotos.Reiniciar(value?.Imagens.Count ?? 0);
        IndiceImagem = 0;
        NotificarImagem();
    }

    partial void OnIndiceImagemChanged(int value) => NotificarImagem();

    private void NotificarImagem()
    {
        OnPropertyChanged(nameof(ImagemAtual));
        OnPropertyChanged(nameof(SemImagem));
        OnPropertyChanged(nameof(IndicadoresFotos));
        OnPropertyChanged(nameof(TotalImagens));
        OnPropertyChanged(nameof(TemVariasImagens));
        OnPropertyChanged(nameof(TemImagemAnterior));
        OnPropertyChanged(nameof(TemProximaImagem));
        OnPropertyChanged(nameof(ContadorImagens));
    }

    // As setas trocam só a foto do livro atual
    [RelayCommand]
    private void ProximaImagem()
    {
        if (_fotos.Proxima()) IndiceImagem = _fotos.Indice;
    }

    [RelayCommand]
    private void ImagemAnterior()
    {
        if (_fotos.Anterior()) IndiceImagem = _fotos.Indice;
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
            SincronizarCardDeTras();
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
        SincronizarCardDeTras();
        _historico.Clear();
    }

    // ===== Feed =====

    private async Task CarregarFeedAsync()
    {
        // Feed novo: a API já não manda os livros avaliados
        _registro.Limpar();

        var feed = await _service.ObterFeedAsync();

        // Baixa todas as fotos de cada livro pelo HttpClient do app, em paralelo
        await Task.WhenAll(feed.Select(async c =>
        {
            var baixadas = await Task.WhenAll(c.FotosUrls.Select(BaixarParaCacheAsync));
            c.Imagens = baixadas.Where(i => i is not null).Select(i => i!).ToList();
        }));
        Carregando = false;

        Pilha.Clear();
        foreach (var c in feed) Pilha.Add(c);
        ProximoCard();
        SincronizarCardDeTras();
    }

    /// <summary>
    /// Baixa a foto para um arquivo de cache e usa ImageSource.FromFile.
    /// Diferente de FromStream, o Android guarda a imagem já carregada na memória:
    /// quando o card de trás vira o da frente, a capa aparece na hora, sem piscar.
    /// </summary>
    private async Task<ImageSource?> BaixarParaCacheAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var endereco))
            return null;

        try
        {
            var chave = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(url)));
            var caminho = Path.Combine(FileSystem.CacheDirectory, $"match_{chave}{Path.GetExtension(endereco.LocalPath)}");

            if (!File.Exists(caminho))
            {
                var bytes = await _authService.BaixarBytesAsync(endereco);
                var temporario = caminho + ".tmp";
                await File.WriteAllBytesAsync(temporario, bytes);
                File.Move(temporario, caminho, overwrite: true); // nunca deixa arquivo pela metade
            }

            return ImageSource.FromFile(caminho);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MATCH] Falha ao baixar {url}: {ex.Message}");
            return null;
        }
    }

    private void ProximoCard()
    {
        if (Pilha.Count == 0) { CardAtual = null; return; }
        CardAtual = Pilha[0];
        Pilha.RemoveAt(0);
    }

    // AllowConcurrentExecutions: o botão não fica travado esperando a API;
    // quem impede registro duplicado é o _registro.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task CurtirAsync() => AvaliarAsync("Like");

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task PassarAsync() => AvaliarAsync("Pass");

    /// <summary>
    /// Lógica única do ✕, do ♥ e dos gestos de arrastar.
    /// O próximo livro aparece na hora; a API é chamada em seguida.
    /// </summary>
    private async Task AvaliarAsync(string tipo)
    {
        var card = CardAtual;
        var oferecido = LivroSelecionado;
        if (card is null || oferecido is null) return;

        if (!_registro.TentarRegistrar(card.IdLivro)) return; // já registrado

        _historico.Push(card);
        ProximoCard(); // antes de qualquer await: o card que saiu da tela já mostra o próximo

        var resposta = await _service.CurtirAsync(card.IdLivro, tipo, oferecido.IdLivro);

        if (resposta is null)
        {
            // Não foi registrado: libera para tentar de novo (ele volta no próximo carregamento)
            _registro.Liberar(card.IdLivro);
            await Shell.Current.DisplayAlert("Match",
                $"Não foi possível registrar sua escolha para \"{card.Titulo}\". Verifique a internet; o livro pode aparecer de novo.",
                "OK");
            return;
        }

        if (tipo == "Like" && resposta.DeuMatch)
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
    private void Voltar()
    {
        if (_historico.Count == 0) return;
        var anterior = _historico.Pop();
        if (CardAtual is not null) Pilha.Insert(0, CardAtual);
        CardAtual = anterior;
        SincronizarCardDeTras();
        _registro.Liberar(anterior.IdLivro); // pode curtir/pular de novo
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
        SincronizarCardDeTras();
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
