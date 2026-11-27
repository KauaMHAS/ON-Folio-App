// Lógica da tela de Match sem nada de MAUI: pode ser testada sozinha.
// Usada pelo DescobrirViewModel (fotos e registro) e pelo CartaoArrastavel (arraste).

namespace Saori.App.Logica;

/// <summary>Qual foto do livro está aberta e o que mostrar (setas e indicadores).</summary>
public class CarrosselFotos
{
    public int Total { get; private set; }
    public int Indice { get; private set; }

    public bool TemVarias => Total > 1;
    public bool TemAnterior => TemVarias && Indice > 0;
    public bool TemProxima => TemVarias && Indice < Total - 1;

    /// <summary>Um item por foto; true na que está aberta. Vazio com 0 ou 1 foto.</summary>
    public IReadOnlyList<bool> Indicadores =>
        TemVarias ? Enumerable.Range(0, Total).Select(i => i == Indice).ToList() : Array.Empty<bool>();

    /// <summary>Livro novo: sempre começa pela primeira foto.</summary>
    public void Reiniciar(int total)
    {
        Total = Math.Max(0, total);
        Indice = 0;
    }

    public bool Proxima()
    {
        if (!TemProxima) return false;
        Indice++;
        return true;
    }

    public bool Anterior()
    {
        if (!TemAnterior) return false;
        Indice--;
        return true;
    }
}

public enum AcaoArraste { Nenhuma, VoltarAoCentro, Pular, Curtir }

/// <summary>
/// Estado do arraste do card. Decide, ao soltar, se é Pular (esquerda), Curtir (direita)
/// ou se o card volta ao centro. Garante uma ação por card: enquanto um card está
/// saindo da tela, novos arrastes e toques nos botões são ignorados.
/// </summary>
public class EstadoArraste
{
    /// <summary>Fração da largura do card que precisa ser arrastada para valer.</summary>
    public const double FracaoLimite = 0.28;
    public const double LimiteMinimo = 90;
    public const double RotacaoMaxima = 10;

    private double _ultimoX;

    public bool Arrastando { get; private set; }

    /// <summary>true do momento da decisão até o card novo aparecer.</summary>
    public bool Ocupado { get; private set; }

    public double DeslocamentoX => _ultimoX;

    public static double Limite(double largura) =>
        Math.Max(LimiteMinimo, (largura > 0 ? largura : 360) * FracaoLimite);

    /// <summary>Inclinação leve que cresce com o arraste, limitada a 10 graus.</summary>
    public static double Rotacao(double x, double largura)
    {
        var l = largura > 0 ? largura : 360;
        return Math.Clamp(x / l * RotacaoMaxima * 1.5, -RotacaoMaxima, RotacaoMaxima);
    }

    /// <summary>0 a 1: quanto falta para o gesto valer (usado no selo CURTIR/PULAR).</summary>
    public static double Progresso(double x, double largura) =>
        Math.Clamp(Math.Abs(x) / Limite(largura), 0, 1);

    public bool Iniciar()
    {
        if (Ocupado) return false;
        Arrastando = true;
        _ultimoX = 0;
        return true;
    }

    /// <summary>
    /// Guarda a posição do dedo. No Android o evento final chega com TotalX = 0,
    /// por isso a decisão usa o último valor recebido aqui.
    /// </summary>
    public bool Mover(double totalX)
    {
        if (!Arrastando || Ocupado) return false;
        _ultimoX = totalX;
        return true;
    }

    /// <summary>Dedo solto. cancelado = o sistema interrompeu o gesto (nunca registra ação).</summary>
    public AcaoArraste Soltar(double largura, bool cancelado = false)
    {
        if (!Arrastando || Ocupado) return AcaoArraste.Nenhuma;
        Arrastando = false;

        var x = _ultimoX;
        _ultimoX = 0;

        if (cancelado || Math.Abs(x) < Limite(largura))
            return AcaoArraste.VoltarAoCentro;

        Ocupado = true;
        return x > 0 ? AcaoArraste.Curtir : AcaoArraste.Pular;
    }

    /// <summary>Toque no X ou no coração: mesma regra do gesto (só se nada estiver em andamento).</summary>
    public AcaoArraste PedirPeloBotao(bool curtir)
    {
        if (Ocupado || Arrastando) return AcaoArraste.Nenhuma;
        Ocupado = true;
        return curtir ? AcaoArraste.Curtir : AcaoArraste.Pular;
    }

    /// <summary>O card novo já está na tela: libera o próximo gesto.</summary>
    public void Concluir()
    {
        Ocupado = false;
        Arrastando = false;
        _ultimoX = 0;
    }
}

/// <summary>Garante que cada livro seja curtido/pulado uma única vez (gesto, botão ou toque duplo).</summary>
public class RegistroAvaliacoes
{
    private readonly HashSet<int> _avaliados = new();

    /// <summary>true na primeira vez para aquele livro; false se já foi registrado.</summary>
    public bool TentarRegistrar(int idLivro) => _avaliados.Add(idLivro);

    /// <summary>Libera o livro (botão Voltar ou falha ao falar com a API).</summary>
    public void Liberar(int idLivro) => _avaliados.Remove(idLivro);

    /// <summary>Feed novo: a API já não manda os livros avaliados.</summary>
    public void Limpar() => _avaliados.Clear();

    public bool JaAvaliado(int idLivro) => _avaliados.Contains(idLivro);
}

/// <summary>Valores das animações (sem MAUI), para manter tela e testes iguais.</summary>
public static class AnimacaoMatch
{
    /// <summary>Card de trás parado: um pouco menor e mais baixo, com a borda aparecendo.</summary>
    public const double EscalaDeTrasParado = 0.94;
    public const double DeslocamentoDeTrasParado = 26;

    /// <summary>
    /// Botões estilo Tinder: parados são só contorno + vidro escuro transparente.
    /// A cor de preenchimento vai de 0 (parado) a sólida no limite do gesto.
    /// </summary>
    public const double OpacidadeFundoBotao = 0;

    /// <summary>Vidro escuro atrás de cada botão (sempre igual): a capa aparece por trás.</summary>
    public const double OpacidadeVidroBotao = 0.32;

    public static double EscalaDeTras(double progresso) =>
        EscalaDeTrasParado + (1 - EscalaDeTrasParado) * Math.Clamp(progresso, 0, 1);

    public static double DeslocamentoDeTras(double progresso) =>
        DeslocamentoDeTrasParado * (1 - Math.Clamp(progresso, 0, 1));

    /// <summary>O botão do lado do gesto cresce até 14% e ganha brilho.</summary>
    public static double EscalaBotao(double progresso) => 1 + 0.14 * Math.Clamp(progresso, 0, 1);

    public static double OpacidadeFundo(double progresso) =>
        OpacidadeFundoBotao + (1 - OpacidadeFundoBotao) * Math.Clamp(progresso, 0, 1);

    public static double OpacidadeBrilho(double progresso) => 0.45 * Math.Clamp(progresso, 0, 1);

    /// <summary>O ícone colorido vira branco conforme o botão se enche de cor.</summary>
    public static double OpacidadeIconeBranco(double progresso) => Math.Clamp(progresso, 0, 1);

    /// <summary>Selo aparece com o arraste e cresce de 85% a 100%.</summary>
    public static double EscalaSelo(double progresso) => 0.85 + 0.15 * Math.Clamp(progresso, 0, 1);

    /// <summary>Volta elástica discreta: passa um pouco do centro e assenta (overshoot pequeno).</summary>
    public static double MolaDiscreta(double t)
    {
        t = Math.Clamp(t, 0, 1);
        const double s = 1.1; // quanto maior, mais "elástico"
        var u = t - 1;
        return 1 + (s + 1) * u * u * u + s * u * u;
    }
}
