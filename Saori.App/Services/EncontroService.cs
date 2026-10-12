using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Saori.App.Models;

namespace Saori.App.Services;

/// <summary>Encontro = null e Erro = null significa "não há encontro ativo".</summary>
public record RespostaEncontro(EncontroDto? Encontro, string? Erro);

public class EncontroService
{
    private readonly HttpClient _http;
    private readonly AuthService _authService;

    public EncontroService(HttpClient http, AuthService authService)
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

    private static async Task<string> LerErroAsync(HttpResponseMessage resposta)
    {
        try
        {
            var texto = await resposta.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(texto);
            if (doc.RootElement.TryGetProperty("erro", out var erro) &&
                erro.GetString() is { Length: > 0 } mensagem)
                return mensagem;
        }
        catch { /* corpo vazio ou não-JSON */ }

        return resposta.StatusCode == HttpStatusCode.Unauthorized
            ? "Sua sessão expirou. Entre novamente."
            : "Não foi possível concluir. Tente de novo.";
    }

    private async Task<RespostaEncontro> LerEncontroAsync(HttpResponseMessage resposta)
    {
        if (!resposta.IsSuccessStatusCode)
            return new RespostaEncontro(null, await LerErroAsync(resposta));

        var encontro = await resposta.Content.ReadFromJsonAsync<EncontroDto>();
        return new RespostaEncontro(encontro, null);
    }

    /// <summary>Se Erro não for nulo, a lista não foi carregada.</summary>
    public async Task<(List<PontoParceiroDto> Lista, string? Erro)> ListarPontosAsync()
    {
        try
        {
            await AnexarTokenAsync();
            using var resposta = await _http.GetAsync("api/encontros/pontos");

            if (!resposta.IsSuccessStatusCode)
            {
                var detalhe = await LerErroAsync(resposta);
                return (new(), $"{detalhe} (código {(int)resposta.StatusCode})");
            }

            var lista = await resposta.Content.ReadFromJsonAsync<List<PontoParceiroDto>>() ?? new();
            return (lista, null);
        }
        catch (Exception ex)
        {
            return (new(), $"Sem conexão com o servidor. ({ex.GetType().Name})");
        }
    }

    public async Task<RespostaEncontro> ObterDoMatchAsync(int idMatch)
    {
        try
        {
            await AnexarTokenAsync();
            using var resposta = await _http.GetAsync($"api/encontros/match/{idMatch}");

            if (resposta.StatusCode == HttpStatusCode.NoContent)
                return new RespostaEncontro(null, null);

            return await LerEncontroAsync(resposta);
        }
        catch { return new RespostaEncontro(null, "Sem conexão com o servidor."); }
    }

    public async Task<RespostaEncontro> ProporAsync(int idMatch, int idPonto, DateTimeOffset dataHora)
    {
        try
        {
            await AnexarTokenAsync();
            using var resposta = await _http.PostAsJsonAsync("api/encontros",
                new { matchId = idMatch, pontoTrocaId = idPonto, dataHora });
            return await LerEncontroAsync(resposta);
        }
        catch { return new RespostaEncontro(null, "Sem conexão com o servidor."); }
    }

    public Task<RespostaEncontro> AceitarAsync(int id) => AcaoAsync(id, "aceitar");
    public Task<RespostaEncontro> RecusarAsync(int id) => AcaoAsync(id, "recusar");
    public Task<RespostaEncontro> CancelarAsync(int id) => AcaoAsync(id, "cancelar");

    private async Task<RespostaEncontro> AcaoAsync(int id, string acao)
    {
        try
        {
            await AnexarTokenAsync();
            using var resposta = await _http.PostAsync($"api/encontros/{id}/{acao}", null);
            return await LerEncontroAsync(resposta);
        }
        catch { return new RespostaEncontro(null, "Sem conexão com o servidor."); }
    }
}