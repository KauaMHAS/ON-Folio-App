using System.Net.Http.Headers;
using System.Net.Http.Json;
using Saori.App.Models;

namespace Saori.App.Services;

public class DescobrirService
{
    private readonly HttpClient _http;
    private readonly AuthService _authService;

    public DescobrirService(HttpClient http, AuthService authService)
    {
        _http = http;
        _authService = authService;
    }

    private async Task AnexarTokenAsync()
    {
        var token = await _authService.ObterTokenAsync();

        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrWhiteSpace(token)
                ? null
                : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<List<CardLivroDto>> ObterFeedAsync()
    {
        await AnexarTokenAsync();

        using var resposta = await _http.GetAsync("api/descobrir/feed");

        if (!resposta.IsSuccessStatusCode)
        {
            var detalhes = await resposta.Content.ReadAsStringAsync();

            await Shell.Current.DisplayAlert(
                "Erro ao carregar livros",
                $"HTTP {(int)resposta.StatusCode}\n{detalhes}",
                "OK");

            return new();
        }

        return await resposta.Content
            .ReadFromJsonAsync<List<CardLivroDto>>() ?? new();
    }

    public async Task<CurtirResponse?> CurtirAsync(
        int idLivro,
        string tipo,
        int idLivroOferecido)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PostAsJsonAsync(
            "api/descobrir/curtir",
            new { idLivro, tipo, idLivroOferecido });

        if (!resposta.IsSuccessStatusCode)
            return null;

        return await resposta.Content.ReadFromJsonAsync<CurtirResponse>();
    }

    public async Task<bool> PodeParticiparAsync()
    {
        await AnexarTokenAsync();

        using var resposta = await _http.GetAsync(
            "api/descobrir/pode-participar");

        // Mantém o comportamento anterior: a API valida as ações.
        if (!resposta.IsSuccessStatusCode)
            return true;

        var dados = await resposta.Content
            .ReadFromJsonAsync<Dictionary<string, bool>>();

        return dados is not null
            && dados.TryGetValue("pode", out var pode)
            && pode;
    }

    public async Task<List<CardLivroDto>> ObterRecusadosAsync()
    {
        await AnexarTokenAsync();

        using var resposta = await _http.GetAsync(
            "api/descobrir/recusados");

        if (!resposta.IsSuccessStatusCode)
            return new();

        return await resposta.Content
            .ReadFromJsonAsync<List<CardLivroDto>>() ?? new();
    }

    public async Task<bool> ReconsiderarAsync(int idLivro)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.DeleteAsync(
            $"api/descobrir/recusados/{idLivro}");

        return resposta.IsSuccessStatusCode;
    }
}