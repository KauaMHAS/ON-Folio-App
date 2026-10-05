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

    private static readonly System.Text.Json.JsonSerializerOptions OpcoesJson = new() { PropertyNameCaseInsensitive = true };

    public async Task<ConfirmacaoTrocaDto?> ObterConfirmacaoAsync(int idMatch)
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync($"api/match/{idMatch}/confirmacao");
        return resposta.IsSuccessStatusCode
            ? await resposta.Content.ReadFromJsonAsync<ConfirmacaoTrocaDto>()
            : null;
    }

    public async Task<(ConfirmacaoTrocaDto? dados, string? erro)> ConfirmarTrocaAsync(int idMatch)
    {
        await AnexarTokenAsync();
        return await LerConfirmacaoAsync(await _http.PostAsync($"api/match/{idMatch}/confirmar-troca", null));
    }

    public async Task<(ConfirmacaoTrocaDto? dados, string? erro)> RetirarConfirmacaoAsync(int idMatch)
    {
        await AnexarTokenAsync();
        return await LerConfirmacaoAsync(await _http.DeleteAsync($"api/match/{idMatch}/confirmar-troca"));
    }

    private static async Task<(ConfirmacaoTrocaDto?, string?)> LerConfirmacaoAsync(HttpResponseMessage resposta)
    {
        var corpo = await resposta.Content.ReadAsStringAsync();

        if (resposta.IsSuccessStatusCode)
            return (System.Text.Json.JsonSerializer.Deserialize<ConfirmacaoTrocaDto>(corpo, OpcoesJson), null);

        try
        {
            var erro = System.Text.Json.JsonSerializer.Deserialize<ErroResponse>(corpo, OpcoesJson);
            if (!string.IsNullOrWhiteSpace(erro?.Erro)) return (null, erro.Erro);
        }
        catch (System.Text.Json.JsonException) { /* não era JSON */ }

        return (null, $"Erro {(int)resposta.StatusCode} ao falar com o servidor.");
    }
}