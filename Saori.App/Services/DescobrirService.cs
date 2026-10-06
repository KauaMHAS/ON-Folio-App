using System.Net.Http.Headers;
using System.Net.Http.Json;
using Saori.App.Models;

namespace Saori.App.Services;

public class DescobrirService
{
    private readonly HttpClient _http;
    public DescobrirService(HttpClient http) => _http = http;

    private async Task AnexarTokenAsync()
    {
        var token = await SecureStorage.GetAsync("auth_token");
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<List<CardLivroDto>> ObterFeedAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync("api/descobrir/feed");
        if (!resposta.IsSuccessStatusCode) return new();
        return await resposta.Content.ReadFromJsonAsync<List<CardLivroDto>>() ?? new();
    }

    public async Task<CurtirResponse?> CurtirAsync(int idLivro, string tipo, int idLivroOferecido)
    {
        await AnexarTokenAsync();
        var resposta = await _http.PostAsJsonAsync("api/descobrir/curtir",
            new { idLivro, tipo, idLivroOferecido });
        if (!resposta.IsSuccessStatusCode) return null;
        return await resposta.Content.ReadFromJsonAsync<CurtirResponse>();
    }

    public async Task<bool> PodeParticiparAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync("api/descobrir/pode-participar");
        if (!resposta.IsSuccessStatusCode) return true; // na dúvida, não bloqueia; a API valida de qualquer jeito

        var dados = await resposta.Content.ReadFromJsonAsync<Dictionary<string, bool>>();
        return dados is not null && dados.TryGetValue("pode", out var pode) && pode;
    }

    public async Task<List<CardLivroDto>> ObterRecusadosAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync("api/descobrir/recusados");
        if (!resposta.IsSuccessStatusCode) return new();
        return await resposta.Content.ReadFromJsonAsync<List<CardLivroDto>>() ?? new();
    }

    public async Task<bool> ReconsiderarAsync(int idLivro)
    {
        await AnexarTokenAsync();
        var resposta = await _http.DeleteAsync($"api/descobrir/recusados/{idLivro}");
        return resposta.IsSuccessStatusCode;
    }
}