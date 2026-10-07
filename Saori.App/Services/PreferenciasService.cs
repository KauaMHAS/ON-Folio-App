using System.Net.Http.Headers;
using System.Net.Http.Json;
using Saori.App.Models;

namespace Saori.App.Services;

public class PreferenciasService
{
    private readonly HttpClient _http;
    private readonly AuthService _authService;

    public PreferenciasService(HttpClient http, AuthService authService)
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

    public async Task<PreferenciasDto?> ObterAsync()
    {
        await AnexarTokenAsync();

        using var resposta = await _http.GetAsync("api/preferencias");

        return resposta.IsSuccessStatusCode
            ? await resposta.Content.ReadFromJsonAsync<PreferenciasDto>()
            : null;
    }

    public async Task<bool> AtualizarGenerosAsync(List<string> itens)
        => await AtualizarListaAsync("generos", itens);

    public async Task<bool> AtualizarAutoresAsync(List<string> itens)
        => await AtualizarListaAsync("autores", itens);

    public async Task<bool> AtualizarIdiomasAsync(List<string> itens)
        => await AtualizarListaAsync("idiomas", itens);

    private async Task<bool> AtualizarListaAsync(
        string caminho,
        List<string> itens)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PutAsJsonAsync(
            $"api/preferencias/{caminho}",
            new { itens });

        return resposta.IsSuccessStatusCode;
    }

    public async Task<bool> AtualizarFaixaEtariaAsync(string? faixaEtaria)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PutAsJsonAsync(
            "api/preferencias/faixa-etaria",
            new { faixaEtaria });

        return resposta.IsSuccessStatusCode;
    }

    public async Task<bool> AdicionarBloqueioAsync(
        string titulo,
        string? autor)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PostAsJsonAsync(
            "api/preferencias/bloqueios",
            new { titulo, autor });

        return resposta.IsSuccessStatusCode;
    }

    public async Task<bool> RemoverBloqueioAsync(int id)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.DeleteAsync(
            $"api/preferencias/bloqueios/{id}");

        return resposta.IsSuccessStatusCode;
    }
}