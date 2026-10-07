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
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    // Só adicione Manrope/Playfair se os .ttf existirem em Resources/Fonts
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            // HttpClient: no Android aceita o certificado de teste da API local (só em Debug)
            builder.Services.AddSingleton(_ =>
            {
#if DEBUG && ANDROID
                var handler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (msg, cert, chain, errors) => true
                };
                var http = new HttpClient(handler);
#else
                var http = new HttpClient();
#endif
                http.BaseAddress = new Uri(
                    DeviceInfo.Platform == DevicePlatform.Android
                        ? "https://10.0.2.2:7286/"
                        : "https://localhost:7286/");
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
            builder.Services.AddTransient<EditarLivroViewModel>();
            builder.Services.AddTransient<EditarLivroPage>();
            builder.Services.AddTransient<NotificacoesViewModel>();
            builder.Services.AddTransient<NotificacoesPage>();

            return builder.Build();
        }
    }
}