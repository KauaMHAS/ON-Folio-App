using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Saori.App.Services;

namespace Saori.App
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            CanalNotificacoes.Garantir(this);
            TratarToqueNoPush(Intent); // app estava fechado
        }

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent);
            TratarToqueNoPush(intent); // app já estava aberto
        }

        // O Firebase coloca os dados do push (tipo, referenciaId) nos "extras" do Intent
        private static void TratarToqueNoPush(Intent? intent)
        {
            var tipo = intent?.GetStringExtra("tipo");
            if (string.IsNullOrEmpty(tipo)) return;

            var referencia = int.TryParse(intent!.GetStringExtra("referenciaId"), out var id) ? id : (int?)null;
            intent.RemoveExtra("tipo"); // não repete ao girar a tela

            NavegacaoPush.Agendar(tipo, referencia);
        }
    }
}
