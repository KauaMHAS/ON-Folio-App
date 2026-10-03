using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Saori.App.Models;

namespace Saori.App.Services;

public class AuthService
{
    private readonly HttpClient _http;
    private const string TokenKey = "auth_token";

    // Token da sessão atual
    private static string? _tokenEmMemoria;

    

    public AuthService(HttpClient http)
    {
        _http = http;
    }

    public async Task<(bool sucesso, string? erro)>
        CadastrarAsync(CadastroRequest dados)
    {
        var resposta = await _http.PostAsJsonAsync(
            "api/auth/cadastro", dados);

        if (resposta.IsSuccessStatusCode)
            return (true, null);

        var erro = await resposta.Content
            .ReadFromJsonAsync<ErroResponse>();

        return (
            false,
            erro?.Erro ?? "Não foi possível criar a conta."
        );
    }

    public async Task<(bool sucesso, string? erro)>
        LoginAsync(
            string email,
            string senha,
            bool lembrarDeMim = false)
    {
        var resposta = await _http.PostAsJsonAsync(
            "api/auth/login",
            new LoginRequest
            {
                Email = email,
                Senha = senha
            });

        if (!resposta.IsSuccessStatusCode)
        {
            var erro = await resposta.Content
                .ReadFromJsonAsync<ErroResponse>();

            return (
                false,
                erro?.Erro ?? "Não foi possível fazer login."
            );
        }

        var dados = await resposta.Content
            .ReadFromJsonAsync<LoginResponse>();

        if (dados == null ||
            string.IsNullOrWhiteSpace(dados.Token))
        {
            return (
                false,
                "Token de autenticação inválido."
            );
        }

        // Guarda permanentemente somente se marcado
        if (lembrarDeMim)
        {
            await SecureStorage.SetAsync(
                TokenKey, dados.Token);
        }
        else
        {
            SecureStorage.Remove(TokenKey);
        }

        // Mantém a sessão durante a execução
        _tokenEmMemoria = dados.Token;

        return (true, null);
    }

    public async Task<string?> ObterTokenAsync()
    {
        if (!string.IsNullOrEmpty(_tokenEmMemoria))
            return _tokenEmMemoria;

        try
        {
            return await SecureStorage.GetAsync(TokenKey);
        }
        catch
        {
            SecureStorage.Remove(TokenKey);
            return null;
        }
    }

    public async Task<bool> EstaLogadoAsync()
    {
        var token = await ObterTokenAsync();

        if (string.IsNullOrWhiteSpace(token))
            return false;

        if (!TokenNaoExpirado(token))
        {
            Logout();
            return false;
        }

        return true;
    }

    private static bool TokenNaoExpirado(string token)
    {
        try
        {
            var partes = token.Split('.');

            if (partes.Length != 3)
                return false;

            var payload = partes[1]
                .Replace('-', '+')
                .Replace('_', '/');

            payload = payload.PadRight(
                (payload.Length + 3) / 4 * 4, '=');

            var bytes =
                Convert.FromBase64String(payload);

            using var documento =
                JsonDocument.Parse(bytes);

            if (!documento.RootElement.TryGetProperty(
                "exp", out var expiracao))
                return false;

            var dataExpiracao =
                DateTimeOffset.FromUnixTimeSeconds(
                    expiracao.GetInt64());

            return dataExpiracao >
                DateTimeOffset.UtcNow.AddSeconds(30);
        }
        catch
        {
            return false;
        }
    }

    private async Task AnexarTokenAsync()
    {
        var token = await ObterTokenAsync();

        _http.DefaultRequestHeaders.Authorization =
            string.IsNullOrWhiteSpace(token)
                ? null
                : new AuthenticationHeaderValue(
                    "Bearer", token);
    }

    public async Task<Leitor?> ObterPerfilAsync()
    {
        await AnexarTokenAsync();

        var resposta = await _http.GetAsync(
            "api/leitores/perfil");

        return resposta.IsSuccessStatusCode
            ? await resposta.Content
                .ReadFromJsonAsync<Leitor>()
            : null;
    }

    public void Logout()
    {
        _tokenEmMemoria = null;

        SecureStorage.Remove(TokenKey);

        _http.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<bool> AtualizarPerfilAsync(
        string nome,
        string? bio)
    {
        await AnexarTokenAsync();

        var resposta = await _http.PutAsJsonAsync(
            "api/leitores/perfil",
            new AtualizarPerfilRequest
            {
                Nome = nome,
                Bio = bio
            });

        return resposta.IsSuccessStatusCode;
    }

    public async Task<(bool sucesso, string? erro)>
        AlterarSenhaAsync(
            string senhaAtual,
            string novaSenha)
    {
        await AnexarTokenAsync();

        var resposta = await _http.PostAsJsonAsync(
            "api/auth/alterar-senha",
            new
            {
                senhaAtual,
                novaSenha
            });

        if (resposta.IsSuccessStatusCode)
            return (true, null);

        var erro = await resposta.Content
            .ReadFromJsonAsync<ErroResponse>();

        return (
            false,
            erro?.Erro ?? "Não foi possível alterar a senha."
        );
    }

    public async Task<bool> ExcluirContaAsync()
    {
        await AnexarTokenAsync();

        var resposta = await _http.DeleteAsync(
            "api/leitores/conta");

        if (resposta.IsSuccessStatusCode)
            Logout();

        return resposta.IsSuccessStatusCode;
    }

    public async Task<(bool sucesso, string? url, string? erro)> AtualizarFotoAsync(FileResult foto)
    {
        await AnexarTokenAsync();

        using var content = new MultipartFormDataContent();
        await using var stream = await foto.OpenReadAsync();
        var fotoContent = new StreamContent(stream);
        fotoContent.Headers.ContentType = new MediaTypeHeaderValue(foto.ContentType ?? "image/jpeg");
        content.Add(fotoContent, "foto", foto.FileName);

        var resposta = await _http.PostAsync("api/leitores/foto", content);
        var corpo = await resposta.Content.ReadAsStringAsync();

        if (!resposta.IsSuccessStatusCode)
        {
            // Tenta ler como {"erro": "..."}; se não for JSON, mostra o texto cru da API
            try
            {
                var erro = System.Text.Json.JsonSerializer.Deserialize<ErroResponse>(corpo,
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (!string.IsNullOrWhiteSpace(erro?.Erro)) return (false, null, erro.Erro);
            }
            catch { /* não era JSON */ }

            var resumo = corpo.Length > 350 ? corpo[..350] + "..." : corpo;
            return (false, null, $"HTTP {(int)resposta.StatusCode}: {resumo}");
        }

        var dados = System.Text.Json.JsonSerializer.Deserialize<FotoResponse>(corpo,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return (true, dados?.FotoUrl, null);
    }
    public async Task<ImageSource?> BaixarImagemAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var endereco))
            return null;

        try
        {
            var bytes = await _http.GetByteArrayAsync(endereco);
            return ImageSource.FromStream(() => new MemoryStream(bytes));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[FOTO PERFIL] Falha ao baixar {url}: {ex.Message}");
            return null;
        }
    }
}