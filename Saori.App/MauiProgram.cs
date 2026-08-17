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
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif
            

            // ... dentro de CreateMauiApp(), antes do "return builder.Build();"

            builder.Services.AddSingleton(_ => new HttpClient
            {
                // Emulador Android não enxerga "localhost" da sua máquina — usa 10.0.2.2 no lugar.
                // No Windows Machine, use https://localhost:PORTA/ normalmente.
                BaseAddress = new Uri(DeviceInfo.Platform == DevicePlatform.Android
                    ? "https://10.0.2.2:7278/"// NOS DOISSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS
                    : "https://localhost:7278/") //TROCAR A PORTA DA APIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIIII
            });

            builder.Services.AddSingleton<AuthService>();

            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<CadastroViewModel>();
            builder.Services.AddTransient<CadastroPage>();
            builder.Services.AddTransient<PerfilViewModel>();
            builder.Services.AddTransient<PerfilPage>();
            return builder.Build();
        }
    }
}
