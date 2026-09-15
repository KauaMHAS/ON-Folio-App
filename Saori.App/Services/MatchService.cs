using Saori.App.Models;
using Saori.App.Models.MatchModels;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Saori.App.Services;

public class MatchService
{
    private readonly HttpClient _http;
    public MatchService(HttpClient http) => _http = http;

    private async Task AnexarTokenAsync()
    {
        var token = await SecureStorage.GetAsync("auth_token");
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<int> BuscarNovosAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.PostAsync("api/match/buscar", null);
        if (!resposta.IsSuccessStatusCode) return 0;

        var resultado = await resposta.Content.ReadFromJsonAsync<Dictionary<string, int>>();
        return resultado != null && resultado.TryGetValue("novosMatches", out var n) ? n : 0;
    }

    public async Task<List<MatchDto>> ListarAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync("api/match/meus");
        if (!resposta.IsSuccessStatusCode) return new();
        return await resposta.Content.ReadFromJsonAsync<List<MatchDto>>() ?? new();
    }

    public async Task<bool> ResponderAsync(int idMatch, string status)
    {
        await AnexarTokenAsync();
        var resposta = await _http.PutAsJsonAsync(
            $"api/match/{idMatch}/responder",
            new ResponderMatchRequest { Status = status });
        return resposta.IsSuccessStatusCode;
    }
    public async Task<PerfilPublicoDto?> ObterPerfilPublicoAsync(int idLeitor)
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync($"api/leitores/{idLeitor}/perfil-publico");
        if (!resposta.IsSuccessStatusCode) return null;
        return await resposta.Content.ReadFromJsonAsync<PerfilPublicoDto>();
    }
}