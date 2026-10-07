using System.Net.Http.Headers;
using System.Net.Http.Json;
using Saori.App.Models;

namespace Saori.App.Services;

public class NotificacaoService
{
    private readonly HttpClient _http;
    private readonly AuthService _authService;

    public NotificacaoService(HttpClient http, AuthService authService)
    {
        _http = http;
        _authService = authService;
    }

    private async Task AnexarTokenAsync()
    {
        var token = await _authService.ObterTokenAsync();
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<List<NotificacaoDto>> ListarAsync()
    {
        await AnexarTokenAsync();
        var r = await _http.GetAsync("api/notificacoes");
        return r.IsSuccessStatusCode
            ? await r.Content.ReadFromJsonAsync<List<NotificacaoDto>>() ?? new()
            : new();
    }

    public async Task<int> ContarNaoLidasAsync()
    {
        try
        {
            await AnexarTokenAsync();
            var r = await _http.GetAsync("api/notificacoes/nao-lidas");
            if (!r.IsSuccessStatusCode) return 0;

            var dados = await r.Content.ReadFromJsonAsync<Dictionary<string, int>>();
            return dados is not null && dados.TryGetValue("total", out var t) ? t : 0;
        }
        catch { return 0; } // o contador é secundário: nunca derruba a Home
    }

    public async Task MarcarLidaAsync(int id)
    {
        await AnexarTokenAsync();
        using var r = await _http.PostAsync($"api/notificacoes/{id}/lida", null);
    }

    public async Task MarcarTodasAsync()
    {
        await AnexarTokenAsync();
        using var r = await _http.PostAsync("api/notificacoes/lidas", null);
    }
}