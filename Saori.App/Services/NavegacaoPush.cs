namespace Saori.App.Services;

/// <summary>
/// Quando a pessoa toca num push, o app abre e vai para a tela certa
/// (mesma regra da tela de Notificações).
/// </summary>
public static class NavegacaoPush
{
    private static (string Tipo, int? ReferenciaId)? _pendente;

    public static void Agendar(string tipo, int? referenciaId)
    {
        _pendente = (tipo, referenciaId);
        _ = ExecutarQuandoProntoAsync();
    }

    private static async Task ExecutarQuandoProntoAsync()
    {
        // Espera o app terminar de abrir e o usuário estar logado (área //app).
        // Até ~25 s, porque a API no Render pode estar "acordando".
        for (var i = 0; i < 50; i++)
        {
            await Task.Delay(500);

            var local = await MainThread.InvokeOnMainThreadAsync(
                () => Shell.Current?.CurrentState?.Location?.OriginalString);

            if (local is not null && local.Contains("/app/")) break;
            if (i == 49) return; // não logou: deixa quieto
        }

        var p = _pendente;
        _pendente = null;
        if (p is null) return;

        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            try
            {
                switch (p.Value.Tipo)
                {
                    case "match":
                    case "mensagem":
                    case "confirmacao":
                    case "encontro":
                        if (p.Value.ReferenciaId is int id)
                            await Shell.Current.GoToAsync($"chat?idMatch={id}");
                        break;

                    case "suporte":
                        if (p.Value.ReferenciaId is int idChamado)
                            await Shell.Current.GoToAsync($"chamado?idChamado={idChamado}");
                        break;

                    case "concluida":
                    case "avaliacao":
                    case "geral":
                        await Shell.Current.GoToAsync("//app/trocas");
                        break;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PUSH] Falha ao abrir a tela: {ex.Message}");
            }
        });
    }
}
