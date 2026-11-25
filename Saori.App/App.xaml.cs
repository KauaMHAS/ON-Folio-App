using Microsoft.Extensions.DependencyInjection;
using Saori.App.Services;

namespace Saori.App;

public partial class App : Application
{
    private readonly AuthService _authService;

    public App(IServiceProvider services)
    {
        InitializeComponent();

        // Aplica o tema salvo (Escuro, Claro ou Automático) antes de abrir as telas
        TemaService.Inicializar(this);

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
            // A Activity do Android só existe agora: pinta a barra de status com o tema
            TemaService.AtualizarBarrasDoSistema();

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
