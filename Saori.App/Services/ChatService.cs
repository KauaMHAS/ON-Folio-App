using System.Net.Http.Headers;
using System.Net.Http.Json;
using Saori.App.Models;

namespace Saori.App.Services;

public class ChatService
{
    private readonly HttpClient _http;
    public ChatService(HttpClient http) => _http = http;

    private async Task AnexarTokenAsync()
    {
        var token = await SecureStorage.GetAsync("auth_token");
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<List<MensagemChatDto>> ListarAsync(int idMatch)
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync($"api/match/{idMatch}/mensagens");
        if (!resposta.IsSuccessStatusCode) return new();
        return await resposta.Content.ReadFromJsonAsync<List<MensagemChatDto>>() ?? new();
    }

    public async Task<MensagemChatDto?> EnviarAsync(int idMatch, string texto)
    {
        await AnexarTokenAsync();
        var resposta = await _http.PostAsJsonAsync($"api/match/{idMatch}/mensagens", new { texto });
        if (!resposta.IsSuccessStatusCode) return null;
        return await resposta.Content.ReadFromJsonAsync<MensagemChatDto>();
    }

    public async Task<CabecalhoChatDto?> ObterCabecalhoAsync(int idMatch)
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync($"api/match/{idMatch}/mensagens/cabecalho");
        if (!resposta.IsSuccessStatusCode) return null;
        return await resposta.Content.ReadFromJsonAsync<CabecalhoChatDto>();
    }
}