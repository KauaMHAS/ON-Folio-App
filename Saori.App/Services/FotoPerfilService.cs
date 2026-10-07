namespace Saori.App.Services;

public class FotoPerfilService
{
    private readonly AuthService _authService;

    public FotoPerfilService(AuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Retorna (alterou, novaUrl, erro).
    /// Se o usuário só cancelar, alterou=false e erro=null.
    /// </summary>
    public async Task<(bool alterou, string? novaUrl, string? erro)> EscolherEEnviarAsync()
    {
        try
        {
            var opcao = await Shell.Current.DisplayActionSheet(
                "Foto de perfil",
                "Cancelar",
                null,
                "Escolher dos arquivos",
                "Tirar foto");

            FileResult? foto = null;

            if (opcao == "Escolher dos arquivos")
            {
                foto = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "Escolha uma foto de perfil",
                    FileTypes = FilePickerFileType.Images
                });
            }
            else if (opcao == "Tirar foto")
            {
                if (!MediaPicker.Default.IsCaptureSupported)
                    return (false, null, "Este dispositivo não tem câmera disponível.");

                foto = await MediaPicker.Default.CapturePhotoAsync();
            }
            else
            {
                return (false, null, null); // cancelou
            }

            if (foto is null)
                return (false, null, null);

            var (sucesso, url, erro) = await _authService.AtualizarFotoAsync(foto);

            return sucesso
                ? (true, url, null)
                : (false, null, erro);
        }
        catch (PermissionException)
        {
            return (false, null, "Permissão negada. Libere o acesso aos arquivos/câmera nas configurações do aparelho.");
        }
        catch (FeatureNotSupportedException)
        {
            return (false, null, "Este recurso não é suportado neste dispositivo.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[FOTO PERFIL] {ex}");
            return (false, null, $"{ex.GetType().Name}: {ex.Message}");
        }
    }
}