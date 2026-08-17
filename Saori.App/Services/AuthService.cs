using System.Net.Http.Headers;
using System.Net.Http.Json;
using Saori.App.Models;

namespace Saori.App.Services;

public class AuthService
{
    private readonly HttpClient _http;
    private const string TokenKey = "auth_token";

    public AuthService(HttpClient http) => _http = http;

    public async Task<(bool sucesso, string? erro)> CadastrarAsync(CadastroRequest dados)
    {
        var resposta = await _http.PostAsJsonAsync("api/auth/cadastro", dados);
        if (resposta.IsSuccessStatusCode) return (true, null);

        var erro = await resposta.Content.ReadFromJsonAsync<ErroResponse>();
        return (false, erro?.Erro ?? "Não foi possível criar a conta.");
    }

    public async Task<(bool sucesso, string? erro)> LoginAsync(string email, string senha)
    {
        var resposta = await _http.PostAsJsonAsync("api/auth/login",
            new LoginRequest { Email = email, Senha = senha });

        if (!resposta.IsSuccessStatusCode)
        {
            var erro = await resposta.Content.ReadFromJsonAsync<ErroResponse>();
            return (false, erro?.Erro ?? "Não foi possível fazer login.");
        }

        var dados = await resposta.Content.ReadFromJsonAsync<LoginResponse>();
        await SecureStorage.SetAsync(TokenKey, dados!.Token);
        return (true, null);
    }

    public async Task<bool> EstaLogadoAsync()
    {
        var token = await SecureStorage.GetAsync(TokenKey);
        return !string.IsNullOrEmpty(token);
    }

    private async Task AnexarTokenAsync()
    {
        var token = await SecureStorage.GetAsync(TokenKey);
        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    public void Logout()
    {
        SecureStorage.Remove(TokenKey);
        _http.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<UsuarioDto?> ObterPerfilAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync("api/usuarios/perfil");
        return resposta.IsSuccessStatusCode
            ? await resposta.Content.ReadFromJsonAsync<UsuarioDto>()
            : null;
    }

    public async Task<bool> AtualizarPerfilAsync(string nome, string? cidade)
    {
        await AnexarTokenAsync();
        var resposta = await _http.PutAsJsonAsync("api/usuarios/perfil",
            new AtualizarPerfilRequest { Nome = nome, Cidade = cidade });
        return resposta.IsSuccessStatusCode;
    }
}