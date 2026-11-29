using Microsoft.Extensions.Logging;
using Saori.App.Services;
using Saori.App.ViewModels;
using Saori.App.Views;

namespace Saori.App
{
    public static class MauiProgram
    {
        // false = usa a API publicada no Render (celular em qualquer rede)
        // true  = usa a API rodando no seu PC (só para desenvolver)
        private const bool UsarApiLocal = false;

      
        private const string UrlPublicada = "https://saori-api.onrender.com/";

        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            builder.Services.AddSingleton(_ =>
            {
                HttpClient http;

#if DEBUG && ANDROID
                // Só quando usa a API local: o emulador não confia no certificado de teste.
                // Com a API publicada o certificado é válido e isto não é usado.
                if (UsarApiLocal)
                {
                    http = new HttpClient(new HttpClientHandler
                    {
                        ServerCertificateCustomValidationCallback = (msg, cert, chain, errors) => true
                    });
                }
                else
                {
                    http = new HttpClient();
                }
#else
                http = new HttpClient();
#endif

                // O plano gratuito do Render "dorme": a 1ª chamada pode levar de 30 a 60 s
                http.Timeout = TimeSpan.FromSeconds(60);

                http.BaseAddress = new Uri(UsarApiLocal
                    ? (DeviceInfo.Platform == DevicePlatform.Android
                        ? "https://10.0.2.2:7286/"
                        : "https://localhost:7286/")
                    : UrlPublicada);

                return http;
            });

            // Services
            builder.Services.AddSingleton<AuthService>();
            builder.Services.AddSingleton<LivroService>();
            builder.Services.AddSingleton<TrocaService>();
            builder.Services.AddSingleton<MatchService>();
            builder.Services.AddSingleton<InteresseService>();
            builder.Services.AddSingleton<DescobrirService>();
            builder.Services.AddSingleton<ChatService>();
            builder.Services.AddSingleton<PontoTrocaService>();
            builder.Services.AddSingleton<PreferenciasService>();
            builder.Services.AddSingleton<FotoPerfilService>();
            builder.Services.AddSingleton<BannerPerfilService>();
            builder.Services.AddSingleton<NotificacaoService>();
            builder.Services.AddSingleton<EncontroService>();
            builder.Services.AddSingleton<SuporteService>();
            builder.Services.AddSingleton<BloqueioService>();



            // ViewModels e Pages
            builder.Services.AddTransient<BoasVindasPage>();
            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<CadastroViewModel>();
            builder.Services.AddTransient<CadastroPage>();
            builder.Services.AddTransient<HomeViewModel>();
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<DescobrirViewModel>();
            builder.Services.AddTransient<DescobrirPage>();
            builder.Services.AddTransient<LivrosViewModel>();
            builder.Services.AddTransient<LivrosPage>();
            builder.Services.AddTransient<CadastroLivroViewModel>();
            builder.Services.AddTransient<CadastroLivroPage>();
            builder.Services.AddTransient<EditarLivroViewModel>();
            builder.Services.AddTransient<EditarLivroPage>();
            builder.Services.AddTransient<TrocasViewModel>();
            builder.Services.AddTransient<TrocasPage>();
            builder.Services.AddTransient<TrocaConcluidaViewModel>();
            builder.Services.AddTransient<TrocaConcluidaPage>();
            builder.Services.AddTransient<PerfilViewModel>();
            builder.Services.AddTransient<PerfilPage>();
            builder.Services.AddTransient<PerfilPublicoViewModel>();
            builder.Services.AddTransient<PerfilPublicoPage>();
            builder.Services.AddTransient<EditarPerfilViewModel>();
            builder.Services.AddTransient<EditarPerfilPage>();
            builder.Services.AddTransient<ConfiguracoesViewModel>();
            builder.Services.AddTransient<ConfiguracoesPage>();
            builder.Services.AddTransient<AlterarSenhaViewModel>();
            builder.Services.AddTransient<AlterarSenhaPage>();
            builder.Services.AddTransient<PreferenciasLiterariasViewModel>();
            builder.Services.AddTransient<PreferenciasLiterariasPage>();
            builder.Services.AddTransient<WishlistViewModel>();
            builder.Services.AddTransient<WishlistPage>();
            builder.Services.AddTransient<PontosTrocaViewModel>();
            builder.Services.AddTransient<PontosTrocaPage>();
            builder.Services.AddTransient<ChatViewModel>();
            builder.Services.AddTransient<ChatPage>();
            builder.Services.AddTransient<NotificacoesViewModel>();
            builder.Services.AddTransient<NotificacoesPage>();
            builder.Services.AddTransient<ProporEncontroViewModel>();
            builder.Services.AddTransient<ProporEncontroPage>();
            builder.Services.AddTransient<AlterarEmailViewModel>();
            builder.Services.AddTransient<AlterarEmailPage>();

            // Suporte técnico
            builder.Services.AddTransient<AjudaViewModel>();
            builder.Services.AddTransient<AjudaPage>();
            builder.Services.AddTransient<NovoChamadoViewModel>();
            builder.Services.AddTransient<NovoChamadoPage>();
            builder.Services.AddTransient<MeusChamadosViewModel>();
            builder.Services.AddTransient<MeusChamadosPage>();
            builder.Services.AddTransient<ChamadoViewModel>();
            builder.Services.AddTransient<ChamadoPage>();

            // Bloquear / denunciar
            builder.Services.AddTransient<DenunciarViewModel>();
            builder.Services.AddTransient<DenunciarPage>();
            builder.Services.AddTransient<BloqueadosViewModel>();
            builder.Services.AddTransient<BloqueadosPage>();

            // Usa o renderer que trata o toque na aba já selecionada.
#if ANDROID
            builder.ConfigureMauiHandlers(handlers =>
            {
                handlers.AddHandler<
                    AppShell,
                    Saori.App.Platforms.Android.SaoriShellRenderer>();
            });
#endif

            return builder.Build();
        }
    }
}