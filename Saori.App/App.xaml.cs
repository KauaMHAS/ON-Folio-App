using Microsoft.Extensions.DependencyInjection;
using Saori.App.Services;

namespace Saori.App;

public partial class App : Application
{
    private readonly AuthService _authService;

    public App(IServiceProvider services)
    {
        InitializeComponent();

        UserAppTheme = AppTheme.Light;

        _authService =
            services.GetRequiredService<AuthService>();
    }

    protected override Window CreateWindow(
        IActivationState? activationState)
    {
        var shell = new AppShell();

        bool verificouSessao = false;

        shell.Loaded += async (_, _) =>
        {
            if (verificouSessao)
                return;

            verificouSessao = true;

            if (await _authService.EstaLogadoAsync())
            {
                await shell.GoToAsync("//app/home");
            }
        };

        return new Window(shell);
    }
}