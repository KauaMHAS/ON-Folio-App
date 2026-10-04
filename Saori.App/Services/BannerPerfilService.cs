namespace Saori.App.Services;

public enum BannerAcao { Nenhuma, Escolhido, Remover, Erro }

public record BannerEscolha(BannerAcao Acao, FileResult? Arquivo = null, string? Erro = null);

public class BannerPerfilService
{
    public const long LimiteBytes = 5 * 1024 * 1024;
    private static readonly string[] Extensoes = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    private static readonly FilePickerFileType TiposImagem = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        { DevicePlatform.Android, new[] { "image/jpeg", "image/png", "image/webp", "image/gif" } },
        { DevicePlatform.WinUI, new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" } },
        { DevicePlatform.iOS, new[] { "public.image" } },
        { DevicePlatform.MacCatalyst, new[] { "public.image" } }
    });

    public async Task<BannerEscolha> EscolherAsync(bool temBanner)
    {
        try
        {
            var opcoes = temBanner
                ? new[] { "Escolher foto ou GIF", "Remover banner" }
                : new[] { "Escolher foto ou GIF" };

            var opcao = await Shell.Current.DisplayActionSheet("Banner do perfil", "Cancelar", null, opcoes);

            if (opcao == "Remover banner") return new BannerEscolha(BannerAcao.Remover);
            if (opcao != "Escolher foto ou GIF") return new BannerEscolha(BannerAcao.Nenhuma);

            var arquivo = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Escolha uma foto ou GIF",
                FileTypes = TiposImagem
            });
            if (arquivo is null) return new BannerEscolha(BannerAcao.Nenhuma);

            var extensao = Path.GetExtension(arquivo.FileName).ToLowerInvariant();
            if (!Extensoes.Contains(extensao))
                return new BannerEscolha(BannerAcao.Erro, Erro: "Formato não suportado. Use JPG, PNG, WEBP ou GIF.");

            await using var stream = await arquivo.OpenReadAsync();
            if (stream.CanSeek && stream.Length > LimiteBytes)
            {
                var mb = stream.Length / 1024d / 1024d;
                return new BannerEscolha(BannerAcao.Erro,
                    Erro: $"Esse arquivo tem {mb:0.0} MB e o limite é 5 MB. Escolha um menor.");
            }

            return new BannerEscolha(BannerAcao.Escolhido, arquivo);
        }
        catch (PermissionException)
        {
            return new BannerEscolha(BannerAcao.Erro, Erro: "Permissão negada. Libere o acesso às fotos nas configurações.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[BANNER] {ex}");
            return new BannerEscolha(BannerAcao.Erro, Erro: $"{ex.GetType().Name}: {ex.Message}");
        }
    }
}