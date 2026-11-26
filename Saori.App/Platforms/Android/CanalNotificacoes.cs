using Android.App;
using Android.Content;
using Android.OS;

namespace Saori.App;

/// <summary>
/// Canal "notificacoes" do Android 8+. O push do Firebase usa esse mesmo id
/// (ver ChannelId no EnvioPushWorker da API e o meta-data no AndroidManifest).
/// </summary>
public static class CanalNotificacoes
{
    public const string Id = "notificacoes";

    public static void Garantir(Context contexto)
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.O) return;

        var gerenciador = (NotificationManager?)contexto.GetSystemService(Context.NotificationService);
        if (gerenciador is null || gerenciador.GetNotificationChannel(Id) is not null) return;

        var canal = new NotificationChannel(Id, "Notificações", NotificationImportance.High)
        {
            Description = "Matches, mensagens, encontros e trocas"
        };
        gerenciador.CreateNotificationChannel(canal);
    }
}
