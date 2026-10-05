using System.Net.Http.Headers;

namespace Saori.Api;

public class SupabaseStorageService
{
    private readonly HttpClient _http;
    private readonly string _url;
    private readonly string _bucket;
    private readonly string _chave;
    private bool _bucketVerificado;

    public SupabaseStorageService(HttpClient http, IConfiguration config)
    {
        _http = http;
        _url = (config["Supabase:Url"] ?? throw new InvalidOperationException("Configuração 'Supabase:Url' não encontrada.")).TrimEnd('/');
        _bucket = config["Supabase:Bucket"] ?? "saori";
        _chave = config["Supabase:ServiceKey"] ?? throw new InvalidOperationException("Configuração 'Supabase:ServiceKey' não encontrada (use os User Secrets).");
    }

    private HttpRequestMessage Requisicao(HttpMethod metodo, string rota)
    {
        var req = new HttpRequestMessage(metodo, $"{_url}/storage/v1/{rota}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _chave);
        req.Headers.Add("apikey", _chave);
        return req;
    }

    private async Task GarantirBucketAsync()
    {
        if (_bucketVerificado) return;

        using var req = Requisicao(HttpMethod.Post, "bucket");
        req.Content = System.Net.Http.Json.JsonContent.Create(new { id = _bucket, name = _bucket, @public = true });
        using var _ = await _http.SendAsync(req); // se já existir, o erro é ignorado

        _bucketVerificado = true;
    }

    /// <summary>Envia o arquivo e devolve a URL pública (https://...supabase.co/storage/v1/object/public/...).</summary>
    public async Task<string> UploadAsync(IFormFile arquivo, string pasta)
    {
        await GarantirBucketAsync();

        var extensao = Path.GetExtension(arquivo.FileName).ToLowerInvariant();
        var caminho = $"{pasta}/{Guid.NewGuid()}{extensao}";

        await using var stream = arquivo.OpenReadStream();
        using var req = Requisicao(HttpMethod.Post, $"object/{_bucket}/{caminho}");
        req.Headers.Add("x-upsert", "true");
        req.Content = new StreamContent(stream);
        req.Content.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(arquivo.ContentType) ? "application/octet-stream" : arquivo.ContentType);

        using var resposta = await _http.SendAsync(req);
        if (!resposta.IsSuccessStatusCode)
        {
            var corpo = await resposta.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Supabase respondeu {(int)resposta.StatusCode}: {corpo}");
        }

        return $"{_url}/storage/v1/object/public/{_bucket}/{caminho}";
    }

    /// <summary>Apaga um arquivo enviado antes. URLs antigas (/uploads/...) são ignoradas.</summary>
    public async Task ApagarAsync(string? urlPublica)
    {
        if (string.IsNullOrEmpty(urlPublica)) return;

        var marca = $"/storage/v1/object/public/{_bucket}/";
        var indice = urlPublica.IndexOf(marca, StringComparison.OrdinalIgnoreCase);
        if (indice < 0) return;

        var caminho = urlPublica[(indice + marca.Length)..];
        try
        {
            using var req = Requisicao(HttpMethod.Delete, $"object/{_bucket}/{caminho}");
            using var _ = await _http.SendAsync(req);
        }
        catch { /* limpeza é secundária */ }
    }
}

public static class UrlHelper
{
    /// <summary>URL do Supabase passa direto; caminho antigo (/uploads/...) ganha o endereço desta API.</summary>
    public static string? Absoluta(this HttpRequest request, string? caminho) =>
        string.IsNullOrEmpty(caminho) ? null
        : caminho.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? caminho
        : $"{request.Scheme}://{request.Host}{caminho}";
}