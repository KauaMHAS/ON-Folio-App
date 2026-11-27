using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Saori.App.Models;

namespace Saori.App.Services;

/// <summary>Bloquear, desbloquear e denunciar usuários; conquistas do perfil.</summary>
public class BloqueioService
{
    private readonly HttpClient _http;
    private readonly AuthService _authService;
    private static readonly JsonSerializerOptions OpcoesJson = new() { PropertyNameCaseInsensitive = true };

    public static readonly string[] MotivosDenuncia =
    {
        "Comportamento ofensivo",
        "Assédio",
        "Golpe ou fraude",
        "Perfil falso",
        "Não compareceu ao encontro",
        "Outro"
    };

    public BloqueioService(HttpClient http, AuthService authService)
    {
        _http = http;
        _authService = authService;
    }

    private async Task AnexarTokenAsync()
    {
        var token = await _authService.ObterTokenAsync();
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrWhiteSpace(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    private static async Task<string> LerErroAsync(HttpResponseMessage r, string padrao)
    {
        try
        {
            var erro = JsonSerializer.Deserialize<ErroResponse>(await r.Content.ReadAsStringAsync(), OpcoesJson);
            if (!string.IsNullOrWhiteSpace(erro?.Erro)) return erro.Erro!;
        }
        catch { /* não era JSON */ }
        return padrao;
    }

    public async Task<List<UsuarioBloqueadoDto>> ListarAsync()
    {
        try
        {
            await AnexarTokenAsync();
            using var r = await _http.GetAsync("api/bloqueios");
            return r.IsSuccessStatusCode
                ? await r.Content.ReadFromJsonAsync<List<UsuarioBloqueadoDto>>(OpcoesJson) ?? new()
                : new();
        }
        catch { return new(); }
    }

    /// <summary>Situação entre mim e outro leitor, para montar o menu ⋮.</summary>
    public record StatusUsuario(bool Bloqueado, bool Denunciado);

    /// <summary>null = não deu para saber (sem internet).</summary>
    public async Task<StatusUsuario?> StatusAsync(int idLeitor)
    {
        try
        {
            await AnexarTokenAsync();
            using var r = await _http.GetAsync($"api/bloqueios/status/{idLeitor}");
            if (!r.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
            var raiz = doc.RootElement;
            var denunciado = raiz.TryGetProperty("denunciado", out var d) && d.GetBoolean();
            return new StatusUsuario(raiz.GetProperty("bloqueado").GetBoolean(), denunciado);
        }
        catch { return null; }
    }

    /// <summary>true = eu bloqueei; false = não bloqueei; null = não deu para saber.</summary>
    public async Task<bool?> EuBloqueeiAsync(int idLeitor) => (await StatusAsync(idLeitor))?.Bloqueado;

    public async Task<string?> BloquearAsync(int idLeitor)
    {
        try
        {
            await AnexarTokenAsync();
            using var r = await _http.PostAsJsonAsync("api/bloqueios", new { idLeitor });
            return r.IsSuccessStatusCode ? null : await LerErroAsync(r, "Não foi possível bloquear agora.");
        }
        catch { return "Sem conexão com o servidor."; }
    }

    public async Task<string?> DesbloquearAsync(int idLeitor)
    {
        try
        {
            await AnexarTokenAsync();
            using var r = await _http.DeleteAsync($"api/bloqueios/{idLeitor}");
            return r.IsSuccessStatusCode ? null : await LerErroAsync(r, "Não foi possível desbloquear agora.");
        }
        catch { return "Sem conexão com o servidor."; }
    }

    public async Task<string?> DenunciarAsync(int idLeitor, string motivo, string? descricao, int? idMatch, bool tambemBloquear)
    {
        try
        {
            await AnexarTokenAsync();
            using var r = await _http.PostAsJsonAsync("api/bloqueios/denunciar",
                new { idLeitor, motivo, descricao, idMatch, tambemBloquear });
            return r.IsSuccessStatusCode ? null : await LerErroAsync(r, "Não foi possível enviar a denúncia agora.");
        }
        catch { return "Sem conexão com o servidor."; }
    }

    public async Task<List<ConquistaDto>> ConquistasAsync(int idLeitor)
    {
        try
        {
            await AnexarTokenAsync();
            using var r = await _http.GetAsync($"api/leitores/{idLeitor}/conquistas");
            return r.IsSuccessStatusCode
                ? await r.Content.ReadFromJsonAsync<List<ConquistaDto>>(OpcoesJson) ?? new()
                : new();
        }
        catch { return new(); }
    }
}
