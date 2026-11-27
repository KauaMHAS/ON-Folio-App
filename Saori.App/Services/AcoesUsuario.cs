namespace Saori.App.Services;

/// <summary>
/// Menu ⋮ de outro usuário: bloquear/desbloquear e denunciar.
/// Usado na lista de Trocas (conversas e finalizadas) e no ⋯ do perfil público.
/// </summary>
public static class AcoesUsuario
{
    private const string Bloquear = "🚫  Bloquear";
    private const string Desbloquear = "✅  Desbloquear";
    private const string Denunciar = "🚩  Denunciar";
    private const string JaDenunciado = "🚩  Já denunciado";

    /// <param name="extras">Opções a mais no topo do menu (ex.: "Apagar conversa").</param>
    /// <param name="depoisDeBloquear">O que fazer depois de bloquear. Se for null, vai para a aba Trocas.</param>
    public static async Task MostrarMenuAsync(
        BloqueioService servico,
        int idLeitor,
        string nome,
        int? idMatch,
        IList<(string Texto, Func<Task> Acao)>? extras = null,
        Func<Task>? depoisDeBloquear = null)
    {
        var status = await servico.StatusAsync(idLeitor);
        var bloqueado = status?.Bloqueado == true;
        var denunciado = status?.Denunciado == true;

        var opcoes = new List<string>();
        if (extras is not null) opcoes.AddRange(extras.Select(e => e.Texto));
        opcoes.Add(bloqueado ? Desbloquear : Bloquear);
        opcoes.Add(denunciado ? JaDenunciado : Denunciar);

        var escolha = await Shell.Current.DisplayActionSheet(nome, "Voltar", null, opcoes.ToArray());
        if (escolha is null) return;

        var extra = extras?.FirstOrDefault(e => e.Texto == escolha);
        if (extra?.Acao is not null)
        {
            await extra.Value.Acao();
            return;
        }

        switch (escolha)
        {
            case Bloquear:
                await BloquearAsync(servico, idLeitor, nome, depoisDeBloquear);
                break;

            case Desbloquear:
                var erroDesbloquear = await servico.DesbloquearAsync(idLeitor);
                await Shell.Current.DisplayAlert("Desbloquear",
                    erroDesbloquear ?? $"{nome} foi desbloqueado(a). Os livros dessa pessoa podem voltar a aparecer no Match.", "OK");
                break;

            case JaDenunciado:
                await Shell.Current.DisplayAlert("Denunciar",
                    $"Você já denunciou {nome}. Nossa equipe está analisando e você pode acompanhar " +
                    "em Configurações > Ajuda e suporte > Meus chamados.", "OK");
                break;

            case Denunciar:
                var rota = $"denunciar?idLeitor={idLeitor}&nome={Uri.EscapeDataString(nome)}";
                if (idMatch is int id) rota += $"&idMatch={id}";
                await Shell.Current.GoToAsync(rota);
                break;
        }
    }

    public static async Task BloquearAsync(BloqueioService servico, int idLeitor, string nome,
                                           Func<Task>? depoisDeBloquear = null)
    {
        var ok = await Shell.Current.DisplayAlert(
            $"Bloquear {nome}?",
            "Vocês não vão mais ver os livros um do outro no Match e não poderão conversar. " +
            "Se houver um match em andamento, ele será cancelado. Você pode desbloquear depois em Configurações.",
            "Bloquear", "Voltar");
        if (!ok) return;

        var erro = await servico.BloquearAsync(idLeitor);
        if (erro is not null)
        {
            await Shell.Current.DisplayAlert("Bloquear", erro, "OK");
            return;
        }

        await Shell.Current.DisplayAlert("Bloqueado", $"{nome} foi bloqueado(a).", "OK");

        if (depoisDeBloquear is not null) await depoisDeBloquear();
        else await Shell.Current.GoToAsync("//app/trocas");
    }
}
