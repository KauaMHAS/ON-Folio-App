using Saori.App.Models;
using Saori.App.Models.PontoTrocaModels;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Saori.App.Services;

public class PontoTrocaService
{
    private readonly HttpClient _http;
    public PontoTrocaService(HttpClient http) => _http = http;

    private async Task AnexarTokenAsync()
    {
        var token = await SecureStorage.GetAsync("auth_token");
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<List<PontoTrocaDto>> ListarPontosAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync("api/pontos-troca");
        if (!resposta.IsSuccessStatusCode) return new();
        return await resposta.Content.ReadFromJsonAsync<List<PontoTrocaDto>>() ?? new();
    }

    public async Task<List<LivroResumoDto>> ListarLivrosDoPontoAsync(int idPonto)
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync($"api/pontos-troca/{idPonto}/livros");
        if (!resposta.IsSuccessStatusCode) return new();
        return await resposta.Content.ReadFromJsonAsync<List<LivroResumoDto>>() ?? new();
    }

    public async Task<List<InstituicaoDto>> ListarInstituicoesAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync("api/instituicoes");
        if (!resposta.IsSuccessStatusCode) return new();
        return await resposta.Content.ReadFromJsonAsync<List<InstituicaoDto>>() ?? new();
    }
}