using System.Net.Http.Headers;
using System.Net.Http.Json;
using Saori.App.Models;

namespace Saori.App.Services;

public class InteresseService
{
    private readonly HttpClient _http;
    private readonly AuthService _authService;

    public InteresseService(HttpClient http, AuthService authService)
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

    public async Task<(bool sucesso, string? erro)> AdicionarAsync(
        string titulo,
        string? autor,
        string? genero)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PostAsJsonAsync(
            "api/interesses",
            new AdicionarInteresseRequest
            {
                Titulo = titulo,
                Autor = autor,
                Genero = genero
            });

        if (resposta.IsSuccessStatusCode)
            return (true, null);

        var corpo = await resposta.Content.ReadAsStringAsync();

        try
        {
            var erro = System.Text.Json.JsonSerializer
                .Deserialize<ErroResponse>(
                    corpo,
                    new System.Text.Json.JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

            if (!string.IsNullOrWhiteSpace(erro?.Erro))
                return (false, erro.Erro);
        }
        catch (System.Text.Json.JsonException)
        {
            // A resposta não estava em formato JSON.
        }

        return (
            false,
            resposta.StatusCode == System.Net.HttpStatusCode.Unauthorized
                ? "Sua sessão não foi autorizada. Saia da conta e entre novamente."
                : "Não foi possível adicionar à wishlist.");
    }

    public async Task<List<InteresseDto>> ListarAsync()
    {
        await AnexarTokenAsync();

        using var resposta = await _http.GetAsync("api/interesses");

        if (!resposta.IsSuccessStatusCode)
            return new();

        return await resposta.Content
            .ReadFromJsonAsync<List<InteresseDto>>() ?? new();
    }

    public async Task<bool> RemoverAsync(int id)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.DeleteAsync(
            $"api/interesses/{id}");

        return resposta.IsSuccessStatusCode;
    }
}