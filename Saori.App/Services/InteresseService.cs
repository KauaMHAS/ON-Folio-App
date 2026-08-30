using System.Net.Http.Headers;
using System.Net.Http.Json;
using Saori.App.Models;

namespace Saori.App.Services;

public class InteresseService
{
    private readonly HttpClient _http;
    public InteresseService(HttpClient http) => _http = http;

    private async Task AnexarTokenAsync()
    {
        var token = await SecureStorage.GetAsync("auth_token");
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<(bool sucesso, string? erro)> AdicionarAsync(string titulo, string? autor, string? genero)
    {
        await AnexarTokenAsync();
        var resposta = await _http.PostAsJsonAsync("api/interesses",
            new AdicionarInteresseRequest { Titulo = titulo, Autor = autor, Genero = genero });

        if (resposta.IsSuccessStatusCode) return (true, null);

        var erro = await resposta.Content.ReadFromJsonAsync<ErroResponse>();
        return (false, erro?.Erro ?? "Não foi possível adicionar à wishlist.");
    }

    public async Task<List<InteresseDto>> ListarAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync("api/interesses");
        if (!resposta.IsSuccessStatusCode) return new();
        return await resposta.Content.ReadFromJsonAsync<List<InteresseDto>>() ?? new();
    }

    public async Task<bool> RemoverAsync(int id)
    {
        await AnexarTokenAsync();
        var resposta = await _http.DeleteAsync($"api/interesses/{id}");
        return resposta.IsSuccessStatusCode;
    }
}