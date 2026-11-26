using Android.Gms.Tasks;
using Firebase.Messaging;

namespace Saori.App;

/// <summary>Pega o "endereço" deste celular no Firebase (token de push).</summary>
public static class TokenFirebase
{
    public static System.Threading.Tasks.Task<string?> ObterAsync()
    {
        var tcs = new TaskCompletionSource<string?>();
        try
        {
            FirebaseMessaging.Instance.GetToken().AddOnCompleteListener(new Ouvinte(tcs));
        }
        catch (Exception ex)
        {
            // Ex.: google-services.json ausente
            System.Diagnostics.Debug.WriteLine($"[PUSH] Firebase indisponível: {ex.Message}");
            tcs.TrySetResult(null);
        }
        return tcs.Task;
    }

    private class Ouvinte : Java.Lang.Object, IOnCompleteListener
    {
        private readonly TaskCompletionSource<string?> _tcs;
        public Ouvinte(TaskCompletionSource<string?> tcs) => _tcs = tcs;

        public void OnComplete(Android.Gms.Tasks.Task tarefa) =>
            _tcs.TrySetResult(tarefa.IsSuccessful ? tarefa.Result?.ToString() : null);
    }
}
