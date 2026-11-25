using Android.App;
using Android.Content;
using Android.Content.PM;

namespace Saori.App.Platforms.Android;

// Recebe a volta do navegador depois do login com Google/Facebook (endereço saori://login)
[Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
[IntentFilter(new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "saori",
    DataHost = "login")]
public class WebAuthenticatorCallbackActivity : Microsoft.Maui.Authentication.WebAuthenticatorCallbackActivity
{
}
