namespace Saori.App.Services;

public enum TemaApp
{
    Escuro,
    Claro,
    Automatico
}

/// <summary>
/// Guarda a escolha de tema do usuário e troca as cores do app na hora.
/// As telas usam {DynamicResource ...}, então mudam sozinhas quando as cores daqui mudam.
/// </summary>
public static class TemaService
{
    private const string ChavePreferencia = "tema_app";
    private static bool _ouvindoSistema;

    // Escuro é o padrão: é como o app sempre foi
    public static TemaApp Atual =>
        (TemaApp)Preferences.Default.Get(ChavePreferencia, (int)TemaApp.Escuro);

    public static bool EstaEscuro { get; private set; } = true;

    // ===== Paletas (mesmas chaves nas duas) =====

    private static readonly Dictionary<string, string> Escura = new()
    {
        ["CorDeFundo"] = "#121212",
        ["CorDeFundoTransparente"] = "#00121212",
        ["CorDeFundoMeio"] = "#99121212",
        ["CinzaCampo"] = "#1A1A1A",
        ["CorTexto"] = "#FFFFFF",
        ["AppTexto"] = "#F4F2F8",
        ["CinzaTextoSecundarioEscuro"] = "#8B8394",
        ["AppTextoSecundario"] = "#A39DB3",
        ["CorTextoTerciario"] = "#77727C",
        ["CorTextoSuave"] = "#C7C2CA",
        ["CorBorda"] = "#1A1A1A",
        ["CorBordaForte"] = "#2A2A2A",
        ["DivisoriaEscura"] = "#2A2733",
        ["CorSuperficie2"] = "#2A2733",
        ["CorSuperficieBotao"] = "#141414",
        ["CorCartaoTraseiro"] = "#171717",
        ["CorCartaoNotificacao"] = "#14111C",
        ["CorRoxoFundo"] = "#2A1F45",
        ["CorSucessoFundo"] = "#183A24",
        ["CorSucessoBorda"] = "#245A34",
        ["CorSucesso"] = "#77C98A",
        ["CorErro"] = "#D56A6A",
        ["VermelhoSuave"] = "#26E05252",
        ["VermelhoTexto"] = "#FF8A8A",
        ["RoxoTexto"] = "#C77DFF",
        ["AmareloTexto"] = "#F5C542",
        ["CorTabBar"] = "#161218",
        ["AppFundo"] = "#0E0C14",
        ["AppCard"] = "#17141F",
        ["AppBorda"] = "#262132",
    };

    private static readonly Dictionary<string, string> Clara = new()
    {
        ["CorDeFundo"] = "#F6F5F9",
        ["CorDeFundoTransparente"] = "#00F6F5F9",
        ["CorDeFundoMeio"] = "#99F6F5F9",
        ["CinzaCampo"] = "#FFFFFF",
        ["CorTexto"] = "#1C1922",
        ["AppTexto"] = "#1C1922",
        ["CinzaTextoSecundarioEscuro"] = "#6B6478",
        ["AppTextoSecundario"] = "#6B6478",
        ["CorTextoTerciario"] = "#8E879A",
        ["CorTextoSuave"] = "#4A4555",
        ["CorBorda"] = "#E6E2EC",
        ["CorBordaForte"] = "#D9D4E1",
        ["DivisoriaEscura"] = "#E3DFEA",
        ["CorSuperficie2"] = "#EFEBF5",
        ["CorSuperficieBotao"] = "#FFFFFF",
        ["CorCartaoTraseiro"] = "#ECE8F2",
        ["CorCartaoNotificacao"] = "#FFFFFF",
        ["CorRoxoFundo"] = "#F1E8FC",
        ["CorSucessoFundo"] = "#E3F4E8",
        ["CorSucessoBorda"] = "#B9E0C4",
        ["CorSucesso"] = "#1D7A4A",
        ["CorErro"] = "#C0392B",
        ["VermelhoSuave"] = "#1AC0392B",
        ["VermelhoTexto"] = "#C0392B",
        ["RoxoTexto"] = "#7B2CBF",
        ["AmareloTexto"] = "#A87400",
        ["CorTabBar"] = "#FFFFFF",
        ["AppFundo"] = "#F6F5F9",
        ["AppCard"] = "#FFFFFF",
        ["AppBorda"] = "#E6E2EC",
    };

    /// <summary>Chamado uma vez no construtor do App.</summary>
    public static void Inicializar(Application app)
    {
        if (!_ouvindoSistema)
        {
            // No modo Automático, acompanha quando o usuário troca o tema do celular
            app.RequestedThemeChanged += (_, _) =>
            {
                if (Atual == TemaApp.Automatico)
                    Aplicar(app);
            };
            _ouvindoSistema = true;
        }

        Aplicar(app);
    }

    /// <summary>Salva a escolha do usuário e aplica na hora.</summary>
    public static void Definir(TemaApp tema)
    {
        Preferences.Default.Set(ChavePreferencia, (int)tema);

        if (Application.Current is { } app)
            Aplicar(app);
    }

    private static void Aplicar(Application app)
    {
        var tema = Atual;

        // UserAppTheme faz os controles nativos (Picker, DatePicker, alertas) seguirem o tema
        app.UserAppTheme = tema switch
        {
            TemaApp.Claro => AppTheme.Light,
            TemaApp.Escuro => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };

        EstaEscuro = tema switch
        {
            TemaApp.Claro => false,
            TemaApp.Escuro => true,
            _ => app.PlatformAppTheme != AppTheme.Light
        };

        foreach (var (chave, hex) in EstaEscuro ? Escura : Clara)
            app.Resources[chave] = Color.FromArgb(hex);

        // Ícones que precisam de versão clara/escura
        app.Resources["IconeApple"] = ImageSource.FromFile(EstaEscuro ? "apple_icon_branco.png" : "apple_icon.png");

        AtualizarBarrasDoSistema();
    }

    /// <summary>Cor da barra de status e da barra de navegação do Android.</summary>
    public static void AtualizarBarrasDoSistema()
    {
#if ANDROID
        var janela = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window;
        if (janela is null) return;

        var fundo = Android.Graphics.Color.ParseColor(EstaEscuro ? "#121212" : "#F6F5F9");
        var barraInferior = Android.Graphics.Color.ParseColor(EstaEscuro ? "#161218" : "#FFFFFF");

#pragma warning disable CA1422 // Obsoleto no Android 15, mas ainda funciona nas versões anteriores
        janela.SetStatusBarColor(fundo);
        janela.SetNavigationBarColor(barraInferior);
#pragma warning restore CA1422

        // Ícones da barra (relógio, bateria): escuros no tema claro, claros no escuro
        var controlador = AndroidX.Core.View.WindowCompat.GetInsetsController(janela, janela.DecorView);
        controlador.AppearanceLightStatusBars = !EstaEscuro;
        controlador.AppearanceLightNavigationBars = !EstaEscuro;
#endif
    }
}
