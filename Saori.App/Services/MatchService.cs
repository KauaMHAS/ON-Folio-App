using Saori.App.Models;
using Saori.App.Models.MatchModels;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Saori.App.Services;

public class MatchService
{
    private readonly HttpClient _http;
    private readonly AuthService _authService;

    private static readonly JsonSerializerOptions OpcoesJson = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public MatchService(HttpClient http, AuthService authService)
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

    public async Task<int> BuscarNovosAsync()
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PostAsync(
            "api/match/buscar", null);

        if (!resposta.IsSuccessStatusCode)
            return 0;

        var resultado = await resposta.Content
            .ReadFromJsonAsync<Dictionary<string, int>>();

        return resultado is not null
            && resultado.TryGetValue("novosMatches", out var quantidade)
                ? quantidade
                : 0;
    }

    public async Task<List<MatchDto>> ListarAsync()
    {
        await AnexarTokenAsync();

        using var resposta = await _http.GetAsync("api/match/meus");

        if (!resposta.IsSuccessStatusCode)
        {
            var detalhes = await resposta.Content.ReadAsStringAsync();

            System.Diagnostics.Debug.WriteLine(
                $"[MATCH] HTTP {(int)resposta.StatusCode}: {detalhes}");

            var mensagem =
                resposta.StatusCode == System.Net.HttpStatusCode.Unauthorized
                    ? "Sua sessão não foi autorizada. Saia da conta e entre novamente."
                    : "Não foi possível carregar as conversas. Tente novamente.";

            await Shell.Current.DisplayAlert(
                "Erro ao carregar conversas",
                mensagem,
                "OK");

            return new();
        }

        return await resposta.Content
            .ReadFromJsonAsync<List<MatchDto>>() ?? new();
    }

    /// <summary>Igual ao ListarAsync, mas sem alerta de erro (usado na atualização automática).</summary>
    public async Task<List<MatchDto>> ListarAsyncSilencioso()
    {
        await AnexarTokenAsync();

        using var resposta = await _http.GetAsync("api/match/meus");
        if (!resposta.IsSuccessStatusCode) return new();

        return await resposta.Content.ReadFromJsonAsync<List<MatchDto>>() ?? new();
    }

    public async Task<bool> ResponderAsync(int idMatch, string status)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PutAsJsonAsync(
            $"api/match/{idMatch}/responder",
            new ResponderMatchRequest { Status = status });

        return resposta.IsSuccessStatusCode;
    }

    public async Task<PerfilPublicoDto?> ObterPerfilPublicoAsync(int idLeitor)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.GetAsync(
            $"api/leitores/{idLeitor}/perfil-publico");

        if (!resposta.IsSuccessStatusCode)
            return null;

        return await resposta.Content
            .ReadFromJsonAsync<PerfilPublicoDto>();
    }

    public async Task<ConfirmacaoTrocaDto?> ObterConfirmacaoAsync(int idMatch)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.GetAsync(
            $"api/match/{idMatch}/confirmacao");

        return resposta.IsSuccessStatusCode
            ? await resposta.Content.ReadFromJsonAsync<ConfirmacaoTrocaDto>()
            : null;
    }

    public async Task<(ConfirmacaoTrocaDto? dados, string? erro)>
        ConfirmarTrocaAsync(int idMatch)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PostAsync(
            $"api/match/{idMatch}/confirmar-troca", null);

        return await LerConfirmacaoAsync(resposta);
    }

    public async Task<(ConfirmacaoTrocaDto? dados, string? erro)>
        RetirarConfirmacaoAsync(int idMatch)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.DeleteAsync(
            $"api/match/{idMatch}/confirmar-troca");

        return await LerConfirmacaoAsync(resposta);
    }

    public async Task<(ConfirmacaoTrocaDto? dados, string? erro)>
        CancelarMatchAsync(int idMatch)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PostAsync(
            $"api/match/{idMatch}/cancelar", null);

        return await LerConfirmacaoAsync(resposta);
    }

    /// <summary>Apaga a conversa só da minha lista. Retorna null se deu certo, ou a mensagem de erro.</summary>
    public async Task<string?> ApagarConversaAsync(int idMatch)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.DeleteAsync($"api/match/{idMatch}");
        if (resposta.IsSuccessStatusCode) return null;

        var corpo = await resposta.Content.ReadAsStringAsync();
        try
        {
            var erro = JsonSerializer.Deserialize<ErroResponse>(corpo, OpcoesJson);
            if (!string.IsNullOrWhiteSpace(erro?.Erro)) return erro.Erro;
        }
        catch (JsonException) { }

        return $"Erro {(int)resposta.StatusCode} ao apagar a conversa.";
    }

    private static async Task<(ConfirmacaoTrocaDto? dados, string? erro)>
        LerConfirmacaoAsync(HttpResponseMessage resposta)
    {
        var corpo = await resposta.Content.ReadAsStringAsync();

        if (resposta.IsSuccessStatusCode)
        {
            var dados = JsonSerializer.Deserialize<ConfirmacaoTrocaDto>(
                corpo, OpcoesJson);

            return (dados, null);
        }

        try
        {
            var erro = JsonSerializer.Deserialize<ErroResponse>(
                corpo, OpcoesJson);

            if (!string.IsNullOrWhiteSpace(erro?.Erro))
                return (null, erro.Erro);
        }
        catch (JsonException)
        {
            // A resposta não estava em formato JSON.
        }

        return (
            null,
            $"Erro {(int)resposta.StatusCode} ao falar com o servidor.");
    }
    public async Task<(bool sucesso, string? erro)> AvaliarAsync(int idMatch, int nota, string? comentario)
    {
        await AnexarTokenAsync();

        using var resposta = await _http.PostAsJsonAsync(
            $"api/match/{idMatch}/avaliacao", new { nota, comentario });

        if (resposta.IsSuccessStatusCode) return (true, null);

        var corpo = await resposta.Content.ReadAsStringAsync();
        try
        {
            var erro = JsonSerializer.Deserialize<ErroResponse>(corpo, OpcoesJson);
            if (!string.IsNullOrWhiteSpace(erro?.Erro)) return (false, erro.Erro);
        }
        catch (JsonException) { }

        return (false, $"Erro {(int)resposta.StatusCode} ao enviar a avaliação.");
    }
}