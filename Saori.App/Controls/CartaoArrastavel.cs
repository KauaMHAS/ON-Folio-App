using System.Windows.Input;
using Saori.App.Logica;

namespace Saori.App.Controls;

/// <summary>
/// Card do Match que acompanha o dedo, estilo Tinder.
/// - Arrastou para a direita além do limite: ComandoCurtir. Para a esquerda: ComandoPular.
/// - Soltou antes: volta ao centro com uma mola discreta, sem registrar nada.
/// - Botões ✕ e ♥ usam LancarPularCommand / LancarCurtirCommand: mesma animação e mesma regra.
///
/// Durante o gesto, o controle também anima (procurando pelo x:Name na página):
///   CartaoDeTras (próximo livro: cresce até o tamanho normal)
///   SeloCurtir / SeloPular (aparecem aos poucos)
///   BotaoCurtir / BotaoPular, FundoCurtir / FundoPular, BrilhoCurtir / BrilhoPular
///   ImagemFrente (espera a capa nova aparecer antes de trocar o card de trás)
///
/// Este controle fica parado recebendo o gesto e move só o Content
/// (no Android, mover a própria área do gesto faz o card "tremer").
/// </summary>
public class CartaoArrastavel : ContentView
{
    public static readonly BindableProperty ComandoPularProperty =
        BindableProperty.Create(nameof(ComandoPular), typeof(ICommand), typeof(CartaoArrastavel));

    public static readonly BindableProperty ComandoCurtirProperty =
        BindableProperty.Create(nameof(ComandoCurtir), typeof(ICommand), typeof(CartaoArrastavel));

    public static readonly BindableProperty ComandoVoltarProperty =
        BindableProperty.Create(nameof(ComandoVoltar), typeof(ICommand), typeof(CartaoArrastavel));

    public static readonly BindableProperty ComandoAposTrocaProperty =
        BindableProperty.Create(nameof(ComandoAposTroca), typeof(ICommand), typeof(CartaoArrastavel));

    /// <summary>PassarCommand do ViewModel.</summary>
    public ICommand? ComandoPular
    {
        get => (ICommand?)GetValue(ComandoPularProperty);
        set => SetValue(ComandoPularProperty, value);
    }

    /// <summary>CurtirCommand do ViewModel.</summary>
    public ICommand? ComandoCurtir
    {
        get => (ICommand?)GetValue(ComandoCurtirProperty);
        set => SetValue(ComandoCurtirProperty, value);
    }

    /// <summary>VoltarCommand do ViewModel (bloqueado enquanto um card está saindo).</summary>
    public ICommand? ComandoVoltar
    {
        get => (ICommand?)GetValue(ComandoVoltarProperty);
        set => SetValue(ComandoVoltarProperty, value);
    }

    /// <summary>SincronizarCardDeTrasCommand: chamado quando a capa nova da frente já apareceu.</summary>
    public ICommand? ComandoAposTroca
    {
        get => (ICommand?)GetValue(ComandoAposTrocaProperty);
        set => SetValue(ComandoAposTrocaProperty, value);
    }

    public ICommand LancarPularCommand { get; }
    public ICommand LancarCurtirCommand { get; }
    public ICommand VoltarCommand { get; }

    private readonly EstadoArraste _estado = new();
    private readonly Dictionary<string, VisualElement?> _pecas = new();

    private double Largura => Width > 0 ? Width : 360;

    public CartaoArrastavel()
    {
        var pan = new PanGestureRecognizer();
        pan.PanUpdated += AoArrastar;
        GestureRecognizers.Add(pan);

        LancarPularCommand = new Command(async () => await PeloBotaoAsync(curtir: false));
        LancarCurtirCommand = new Command(async () => await PeloBotaoAsync(curtir: true));
        VoltarCommand = new Command(() =>
        {
            if (_estado.Ocupado || _estado.Arrastando) return; // não volta no meio de uma saída
            ComandoVoltar?.Execute(null);
        });
    }

    // ===== Peças da página que reagem ao gesto =====

    private VisualElement? Peca(string nome)
    {
        if (!_pecas.TryGetValue(nome, out var peca) || peca is null)
            _pecas[nome] = peca = this.FindByName<VisualElement>(nome);
        return peca;
    }

    private VisualElement? CartaoDeTras => Peca("CartaoDeTras");

    // ===== Gesto =====

    private void AoArrastar(object? sender, PanUpdatedEventArgs e)
    {
        var cartao = Content;
        if (cartao is null) return;

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                if (!_estado.Iniciar()) return;
                this.AbortAnimation("volta");
                break;

            case GestureStatus.Running:
                if (!_estado.Mover(e.TotalX)) return;
                Posicionar(e.TotalX, e.TotalY * 0.1);
                break;

            case GestureStatus.Completed:
            case GestureStatus.Canceled:
                var acao = _estado.Soltar(Largura, cancelado: e.StatusType == GestureStatus.Canceled);
                _ = AplicarAsync(acao);
                break;
        }
    }

    private async Task PeloBotaoAsync(bool curtir)
    {
        var acao = _estado.PedirPeloBotao(curtir);
        if (acao == AcaoArraste.Nenhuma) return; // já tem um card saindo
        await AplicarAsync(acao);
    }

    private Task AplicarAsync(AcaoArraste acao) => acao switch
    {
        AcaoArraste.VoltarAoCentro => VoltarAoCentroAsync(),
        AcaoArraste.Curtir => LancarAsync(direita: true),
        AcaoArraste.Pular => LancarAsync(direita: false),
        _ => Task.CompletedTask
    };

    /// <summary>Coloca o card na posição x e faz todo o resto acompanhar.</summary>
    private void Posicionar(double x, double y)
    {
        if (Content is not { } cartao) return;

        cartao.TranslationX = x;
        cartao.TranslationY = y;
        cartao.Rotation = EstadoArraste.Rotacao(x, Largura);
        AplicarProgresso(x);
    }

    private void AplicarProgresso(double x)
    {
        var p = EstadoArraste.Progresso(x, Largura);
        var curtindo = x > 0;

        // Selo do lado do gesto aparece aos poucos
        DefinirSelo("SeloCurtir", curtindo ? p : 0);
        DefinirSelo("SeloPular", curtindo ? 0 : p);

        // Próximo livro cresce até o tamanho normal
        if (CartaoDeTras is { } tras)
        {
            tras.Scale = AnimacaoMatch.EscalaDeTras(p);
            tras.TranslationY = AnimacaoMatch.DeslocamentoDeTras(p);
        }

        // Botão do lado do gesto cresce, fica sólido e brilha
        DefinirBotao("Curtir", curtindo ? p : 0);
        DefinirBotao("Pular", curtindo ? 0 : p);
    }

    private void DefinirSelo(string nome, double p)
    {
        if (Peca(nome) is not { } selo) return;
        selo.Opacity = p;
        selo.Scale = AnimacaoMatch.EscalaSelo(p);
    }

    private void DefinirBotao(string lado, double p)
    {
        if (Peca("Botao" + lado) is { } botao) botao.Scale = AnimacaoMatch.EscalaBotao(p);
        if (Peca("Fundo" + lado) is { } fundo) fundo.Opacity = AnimacaoMatch.OpacidadeFundo(p);
        if (Peca("Brilho" + lado) is { } brilho)
        {
            brilho.Opacity = AnimacaoMatch.OpacidadeBrilho(p);
            brilho.Scale = 1 + 0.3 * p;
        }

        // Ícone colorido vira branco conforme o botão se enche de cor
        var branco = AnimacaoMatch.OpacidadeIconeBranco(p);
        if (Peca("IconeBranco" + lado) is { } b) b.Opacity = branco;
        if (Peca("Icone" + lado) is { } c) c.Opacity = 1 - branco;
    }

    // ===== Soltou antes do limite: volta com mola discreta =====

    private Task VoltarAoCentroAsync()
    {
        if (Content is not { } cartao) return Task.CompletedTask;

        var x0 = cartao.TranslationX;
        var y0 = cartao.TranslationY;
        var tcs = new TaskCompletionSource();

        var animacao = new Animation(t =>
        {
            // t vai de 0 a 1 com a mola (passa 4,5% do centro e assenta)
            var x = x0 * (1 - t);
            cartao.TranslationX = x;
            cartao.TranslationY = y0 * (1 - t);
            cartao.Rotation = EstadoArraste.Rotacao(x, Largura);
            AplicarProgresso(x); // selo, próximo card e botões voltam junto
        }, 0, 1, new Easing(AnimacaoMatch.MolaDiscreta));

        animacao.Commit(this, "volta", length: 340, finished: (_, interrompida) =>
        {
            // Interrompida = a pessoa pegou o card de novo: não puxa para o centro
            if (!interrompida) Posicionar(0, 0);
            tcs.TrySetResult();
        });
        return tcs.Task;
    }

    // ===== Confirmou: sai pelo lado e o próximo assume =====

    private async Task LancarAsync(bool direita)
    {
        var cartao = Content;
        var comando = direita ? ComandoCurtir : ComandoPular;

        if (cartao is null || comando is null || !comando.CanExecute(null))
        {
            _estado.Concluir();
            await VoltarAoCentroAsync();
            return;
        }

        try
        {
            // Saída pelo lado: card, selo, próximo livro e botão animam juntos
            var x0 = cartao.TranslationX;
            var y0 = cartao.TranslationY;
            var destino = (direita ? 1 : -1) * Largura * 1.5;
            var saida = new TaskCompletionSource();

            new Animation(t =>
            {
                var x = x0 + (destino - x0) * t;
                cartao.TranslationX = x;
                cartao.TranslationY = y0 + 40 * t;
                cartao.Rotation = EstadoArraste.Rotacao(x, Largura);
                AplicarProgresso(x);
            }, 0, 1, Easing.CubicIn)
                .Commit(this, "saida", length: 250, finished: (_, _) => saida.TrySetResult());

            await saida.Task;

            // Registra (o ViewModel troca para o próximo livro na hora).
            // O card de trás ainda mostra esse mesmo livro, no tamanho normal.
            comando.Execute(null);

            // A frente volta ao centro já com o livro novo, igual ao card de trás
            cartao.TranslationX = 0;
            cartao.TranslationY = 0;
            cartao.Rotation = 0;
            DefinirSelo("SeloCurtir", 0);
            DefinirSelo("SeloPular", 0);

            // Botões voltam ao normal com suavidade
            _ = RepousarBotoesAsync();

            // Só troca o card de trás depois que a capa da frente apareceu: sem piscar
            await EsperarCapaDaFrenteAsync();
            ComandoAposTroca?.Execute(null);

            if (CartaoDeTras is { } tras)
            {
                await Task.WhenAll(
                    tras.ScaleTo(AnimacaoMatch.EscalaDeTrasParado, 180, Easing.CubicOut),
                    tras.TranslateTo(0, AnimacaoMatch.DeslocamentoDeTrasParado, 180, Easing.CubicOut));
            }
        }
        finally
        {
            _estado.Concluir();
        }
    }

    private async Task RepousarBotoesAsync()
    {
        var tarefas = new List<Task>();
        foreach (var lado in new[] { "Curtir", "Pular" })
        {
            if (Peca("Botao" + lado) is { } b) tarefas.Add(b.ScaleTo(1, 160, Easing.CubicOut));
            if (Peca("Fundo" + lado) is { } f) tarefas.Add(f.FadeTo(AnimacaoMatch.OpacidadeFundoBotao, 160));
            if (Peca("Brilho" + lado) is { } g) tarefas.Add(g.FadeTo(0, 160));
            if (Peca("IconeBranco" + lado) is { } ib) tarefas.Add(ib.FadeTo(0, 160));
            if (Peca("Icone" + lado) is { } ic) tarefas.Add(ic.FadeTo(1, 160));
        }
        await Task.WhenAll(tarefas);
    }

    /// <summary>Espera a imagem nova da frente carregar (no máximo ~0,4 s).</summary>
    private async Task EsperarCapaDaFrenteAsync()
    {
        await Task.Delay(32); // dá tempo da troca de imagem começar

        if (Peca("ImagemFrente") is not Image imagem || imagem.Source is null) return;

        for (var i = 0; i < 24 && imagem.IsLoading; i++)
            await Task.Delay(16);
    }
}
