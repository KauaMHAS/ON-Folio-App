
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

            bool estaLogado = false;

            try
            {
                estaLogado =
                    await _authService.EstaLogadoAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Erro ao verificar sessão: {ex.Message}");
            }

            if (estaLogado)
            {
                // Usuário possui uma sessão salva.
                await shell.GoToAsync("//app/home");
            }
            else
            {
                // Usuário não possui sessão salva.
                await shell.GoToAsync("//boas-vindas");
            }
        };

        return new Window(shell);
    }
}
