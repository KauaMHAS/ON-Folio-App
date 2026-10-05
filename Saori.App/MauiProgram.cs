using Microsoft.Extensions.Logging;
using Saori.App.Services;
using Saori.App.ViewModels;
using Saori.App.Views;

namespace Saori.App
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();




            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                var ex = args.ExceptionObject as Exception;
                System.Diagnostics.Debug.WriteLine("========== ERRO GLOBAL CAPTURADO ==========");
                System.Diagnostics.Debug.WriteLine(ex?.ToString());
                System.Diagnostics.Debug.WriteLine("============================================");
            };

            TaskScheduler.UnobservedTaskException += (sender, args) =>
            {
                System.Diagnostics.Debug.WriteLine("========== ERRO DE TASK CAPTURADO ==========");
                System.Diagnostics.Debug.WriteLine(args.Exception.ToString());
                System.Diagnostics.Debug.WriteLine("=============================================");
                args.SetObserved();
            };

            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("Manrope-Regular.ttf", "ManropeRegular");
                    fonts.AddFont("Manrope-SemiBold.ttf", "ManropeSemiBold");
                    fonts.AddFont("Manrope-ExtraBold.ttf", "ManropeExtraBold");
                    fonts.AddFont("PlayfairDisplay-Bold.ttf", "PlayfairBold");
                });
            // NAVEGAÇÃO DA BARRA INFERIOR
            builder.ConfigureMauiHandlers(handlers =>
            {

#if ANDROID
                handlers.AddHandler<Shell,
                    Saori.App.Platforms.Android.SaoriShellRenderer>();
#endif
            });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            builder.Services.AddSingleton(_ =>
            {
                var handler = new HttpClientHandler();

#if DEBUG && ANDROID
                handler.ServerCertificateCustomValidationCallback =
                    HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
#endif

                return new HttpClient(handler)
                {
                    BaseAddress = new Uri(
                        DeviceInfo.Platform == DevicePlatform.Android
                            ? "https://10.0.2.2:7286/"
                            : "https://localhost:7286/"),

                    Timeout = TimeSpan.FromSeconds(30)
                };
            });



            builder.Services.AddSingleton<AuthService>();
            builder.Services.AddSingleton<LivroService>();
            builder.Services.AddSingleton<InteresseService>();
            builder.Services.AddSingleton<MatchService>();
            builder.Services.AddSingleton<PontoTrocaService>();
            builder.Services.AddSingleton<TrocaService>();
            builder.Services.AddSingleton<ChatService>();
            builder.Services.AddSingleton<DescobrirService>();
            builder.Services.AddSingleton<PreferenciasService>();
            builder.Services.AddSingleton<FotoPerfilService>();
            builder.Services.AddSingleton<BannerPerfilService>();
            builder.Services.AddTransient<TrocaConcluidaViewModel>();
            builder.Services.AddTransient<TrocaConcluidaPage>();
            builder.Services.AddTransient<EditarPerfilViewModel>();
            builder.Services.AddTransient<EditarPerfilPage>();
            builder.Services.AddTransient<ConfiguracoesViewModel>();
            builder.Services.AddTransient<ConfiguracoesPage>();
            builder.Services.AddTransient<AlterarSenhaViewModel>();
            builder.Services.AddTransient<AlterarSenhaPage>();
            builder.Services.AddTransient<PreferenciasLiterariasViewModel>();
            builder.Services.AddTransient<PreferenciasLiterariasPage>();
            builder.Services.AddTransient<PerfilPublicoViewModel>();
            builder.Services.AddTransient<PerfilPublicoPage>();
            builder.Services.AddTransient<BoasVindasPage>();
            builder.Services.AddTransient<DescobrirViewModel>();
            builder.Services.AddTransient<DescobrirPage>();
            builder.Services.AddTransient<LivrosViewModel>();
            builder.Services.AddTransient<LivrosPage>();
            builder.Services.AddTransient<ChatViewModel>();
            builder.Services.AddTransient<ChatPage>();
            builder.Services.AddTransient<TrocasViewModel>();
            builder.Services.AddTransient<TrocasPage>();
            builder.Services.AddTransient<PontosTrocaViewModel>();
            builder.Services.AddTransient<PontosTrocaPage>();
            builder.Services.AddTransient<MatchViewModel>();
            builder.Services.AddTransient<MatchPage>();
            builder.Services.AddTransient<WishlistViewModel>();
            builder.Services.AddTransient<WishlistPage>();
            builder.Services.AddTransient<CadastroLivroViewModel>();
            builder.Services.AddTransient<CadastroLivroPage>();
            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<CadastroViewModel>();
            builder.Services.AddTransient<CadastroPage>();
            builder.Services.AddTransient<PerfilViewModel>();
            builder.Services.AddTransient<PerfilPage>();


            builder.Services.AddTransient<HomeViewModel>();
            builder.Services.AddTransient<HomePage>();

            return builder.Build();
        }
    }
}