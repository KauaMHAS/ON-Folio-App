using Saori.App.Models;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Saori.App.Services;

public class TrocaService
{
    private readonly HttpClient _http;
    private readonly AuthService _authService;

    public TrocaService(HttpClient http, AuthService authService)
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

    public async Task<(bool sucesso, string? erro)> SolicitarAsync(int idMatch)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PostAsJsonAsync(
            "api/trocas",
            new { idMatch });

        if (resposta.IsSuccessStatusCode)
            return (true, null);

        var erro = await resposta.Content.ReadFromJsonAsync<ErroResponse>();

        return (
            false,
            erro?.Erro ?? "Não foi possível solicitar a troca.");
    }

    public async Task<List<TrocaDto>> ListarAsync()
    {
        await AnexarTokenAsync();

        using var resposta = await _http.GetAsync("api/trocas/minhas");

        if (!resposta.IsSuccessStatusCode)
            return new();

        return await resposta.Content
            .ReadFromJsonAsync<List<TrocaDto>>() ?? new();
    }

    public async Task<bool> ResponderAsync(int idTroca, bool aceitar)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PutAsJsonAsync(
            $"api/trocas/{idTroca}/responder",
            new { aceitar });

        return resposta.IsSuccessStatusCode;
    }

    public async Task<bool> EscolherPontoAsync(
        int idTroca,
        int idPontoTroca)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PutAsJsonAsync(
            $"api/trocas/{idTroca}/ponto-troca",
            new { idPontoTroca });

        return resposta.IsSuccessStatusCode;
    }

    public async Task<bool> ConcluirAsync(int idTroca)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PutAsync(
            $"api/trocas/{idTroca}/concluir",
            null);

        return resposta.IsSuccessStatusCode;
    }
}