using Android.App;
using Android.Content;
using AndroidX.Core.App;
using Firebase.Messaging;
using Saori.App.Services;

namespace Saori.App;

/// <summary>
/// Recebe os push do Firebase.
/// App fechado/minimizado: o próprio Android mostra a notificação.
/// App aberto: o Android NÃO mostra sozinho, então mostramos aqui.
/// </summary>
[Service(Exported = false)]
[IntentFilter(new[] { "com.google.firebase.MESSAGING_EVENT" })]
public class ServicoFirebase : FirebaseMessagingService
{
    // O Firebase trocou o token deste celular: avisa a API
    public override void OnNewToken(string token)
    {
        base.OnNewToken(token);

        var auth = IPlatformApplication.Current?.Services.GetService<AuthService>();
        if (auth is not null) _ = auth.RegistrarCelularAsync(forcar: true);
    }

    public override void OnMessageReceived(RemoteMessage mensagem)
    {
        base.OnMessageReceived(mensagem);

        var notificacao = mensagem.GetNotification();
        var titulo = notificacao?.Title ?? "On-Fólio";
        var texto = notificacao?.Body ?? string.Empty;
        var dados = mensagem.Data;

        CanalNotificacoes.Garantir(this);

        // Tocar na notificação abre o app com os dados (tipo, referenciaId)
        var intent = new Intent(this, typeof(MainActivity));
        intent.AddFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
        foreach (var par in dados) intent.PutExtra(par.Key, par.Value);

        var codigo = dados.TryGetValue("idNotificacao", out var idTexto) && int.TryParse(idTexto, out var id)
            ? id
            : System.Environment.TickCount;

        var pendente = PendingIntent.GetActivity(this, codigo, intent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

        var construtor = new NotificationCompat.Builder(this, CanalNotificacoes.Id)
            .SetSmallIcon(Resource.Drawable.ic_notificacao)
            .SetColor(Android.Graphics.Color.ParseColor("#5B1FA6"))
            .SetContentTitle(titulo)
            .SetContentText(texto)
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(texto))
            .SetPriority(NotificationCompat.PriorityHigh)
            .SetAutoCancel(true)
            .SetContentIntent(pendente);

        // Mensagens da mesma conversa substituem a anterior
        var tag = notificacao?.Tag ?? $"notif_{codigo}";

        try
        {
            NotificationManagerCompat.From(this).Notify(tag, 0, construtor.Build());
        }
        catch (Exception ex)
        {
            // Sem permissão de notificação (Android 13+): só ignora
            System.Diagnostics.Debug.WriteLine($"[PUSH] Não foi possível mostrar: {ex.Message}");
        }
    }
}
