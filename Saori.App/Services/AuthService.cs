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

    public async Task<Leitor?> ObterPerfilAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.GetAsync("api/leitores/perfil");
        return resposta.IsSuccessStatusCode
            ? await resposta.Content.ReadFromJsonAsync<Leitor>()
            : null;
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

    public async Task<bool> AtualizarPerfilAsync(string nome, string? bio)
    {
        await AnexarTokenAsync();
        var resposta = await _http.PutAsJsonAsync("api/leitores/perfil",
            new AtualizarPerfilRequest { Nome = nome, Bio = bio });
        return resposta.IsSuccessStatusCode;
    }
    public async Task<(bool sucesso, string? erro)> AlterarSenhaAsync(string senhaAtual, string novaSenha)
    {
        await AnexarTokenAsync();
        var resposta = await _http.PostAsJsonAsync("api/auth/alterar-senha", new { senhaAtual, novaSenha });
        if (resposta.IsSuccessStatusCode) return (true, null);

        var erro = await resposta.Content.ReadFromJsonAsync<ErroResponse>();
        return (false, erro?.Erro ?? "Não foi possível alterar a senha.");
    }

    public async Task<bool> ExcluirContaAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.DeleteAsync("api/leitores/conta");
        return resposta.IsSuccessStatusCode;
    }

}