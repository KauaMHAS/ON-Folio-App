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

    // Cliente sem token, para imagens hospedadas fora da nossa API (Supabase)
    private static readonly HttpClient _httpExterno = new() { Timeout = TimeSpan.FromSeconds(30) };

    private static readonly JsonSerializerOptions OpcoesJson = new() { PropertyNameCaseInsensitive = true };

    public AuthService(HttpClient http)
    {
        _http = http;
    }

    // ===== Cadastro e login =====

    public async Task<(bool sucesso, string? erro)> CadastrarAsync(CadastroRequest dados)
    {
        var resposta = await _http.PostAsJsonAsync("api/auth/cadastro", dados);

        if (resposta.IsSuccessStatusCode)
            return (true, null);

        var erro = await resposta.Content.ReadFromJsonAsync<ErroResponse>();
        return (false, erro?.Erro ?? "Não foi possível criar a conta.");
    }

    public async Task<(bool sucesso, string? erro)> LoginAsync(
        string email,
        string senha,
        bool lembrarDeMim = false)
    {
        var resposta = await _http.PostAsJsonAsync(
            "api/auth/login",
            new LoginRequest { Email = email, Senha = senha });

        if (!resposta.IsSuccessStatusCode)
        {
            var erro = await resposta.Content.ReadFromJsonAsync<ErroResponse>();
            return (false, erro?.Erro ?? "Não foi possível fazer login.");
        }

        var dados = await resposta.Content.ReadFromJsonAsync<LoginResponse>();

        if (dados == null || string.IsNullOrWhiteSpace(dados.Token))
            return (false, "Token de autenticação inválido.");

        // Guarda permanentemente somente se marcado
        if (lembrarDeMim)
            await SecureStorage.SetAsync(TokenKey, dados.Token);
        else
            SecureStorage.Remove(TokenKey);

        // Mantém a sessão durante a execução
        _tokenEmMemoria = dados.Token;

        _ = RegistrarCelularAsync(forcar: true); // push: este celular passa a receber as notificações

        return (true, null);
    }

    // ===== Login com Google / Facebook =====

    public record ResultadoLoginSocial(bool Sucesso, bool Cancelado, string? Erro, bool ContaNova, bool CompletarPerfil);

    /// <summary>
    /// Abre o navegador no login do Google ou do Facebook (passando pela nossa API)
    /// e guarda o token que volta, igual ao login com e-mail e senha.
    /// </summary>
    public async Task<ResultadoLoginSocial> EntrarComProvedorAsync(string provedor, bool lembrarDeMim)
    {
        if (_http.BaseAddress is null)
            return new(false, false, "Endereço da API não configurado.", false, false);

        WebAuthenticatorResult resultado;

        try
        {
            resultado = await WebAuthenticator.Default.AuthenticateAsync(new WebAuthenticatorOptions
            {
                Url = new Uri(_http.BaseAddress, $"api/auth/externo/{provedor}"),
                CallbackUrl = new Uri("saori://login"),
                PrefersEphemeralWebBrowserSession = true
            });
        }
        catch (TaskCanceledException)
        {
            return new(false, true, null, false, false); // a pessoa fechou o navegador
        }
        catch (Exception ex)
        {
            return new(false, false, $"Não foi possível abrir o login: {ex.Message}", false, false);
        }

        if (resultado.Properties.TryGetValue("erro", out var erro) && !string.IsNullOrWhiteSpace(erro))
            return new(false, false, erro, false, false);

        var token = resultado.Properties.TryGetValue("token", out var t) ? t : resultado.AccessToken;

        if (string.IsNullOrWhiteSpace(token) || !TokenNaoExpirado(token))
            return new(false, false, "Token de autenticação inválido.", false, false);

        if (lembrarDeMim)
            await SecureStorage.SetAsync(TokenKey, token);
        else
            SecureStorage.Remove(TokenKey);

        _tokenEmMemoria = token;

        _ = RegistrarCelularAsync(forcar: true); // push

        return new(true, false, null,
            resultado.Properties.ContainsKey("novo"),
            resultado.Properties.ContainsKey("completar"));
    }

    // ===== Sessão =====

    public async Task<string?> ObterTokenAsync()
    {
        if (!string.IsNullOrEmpty(_tokenEmMemoria))
            return _tokenEmMemoria;

        try
        {
            // Guarda em memória também (o Logout precisa dele para desligar o push)
            _tokenEmMemoria = await SecureStorage.GetAsync(TokenKey);
            return _tokenEmMemoria;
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

        _ = RegistrarCelularAsync(); // push (uma vez por abertura do app)
        return true;
    }

    private static bool TokenNaoExpirado(string token)
    {
        try
        {
            var partes = token.Split('.');
            if (partes.Length != 3) return false;

            var payload = partes[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight((payload.Length + 3) / 4 * 4, '=');

            var bytes = Convert.FromBase64String(payload);

            using var documento = JsonDocument.Parse(bytes);

            if (!documento.RootElement.TryGetProperty("exp", out var expiracao))
                return false;

            var dataExpiracao = DateTimeOffset.FromUnixTimeSeconds(expiracao.GetInt64());
            return dataExpiracao > DateTimeOffset.UtcNow.AddSeconds(30);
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
                : new AuthenticationHeaderValue("Bearer", token);
    }

    public void Logout()
    {
        RemoverCelular(_tokenEmMemoria); // este celular para de receber as notificações da conta

        _tokenEmMemoria = null;
        SecureStorage.Remove(TokenKey);
        _http.DefaultRequestHeaders.Authorization = null;
    }

    // ===== Notificações push (Firebase) =====

    private const string PushTokenKey = "push_token_enviado";
    private static bool _celularRegistrado;

    /// <summary>
    /// Pede permissão de notificação (Android 13+), pega o token do Firebase
    /// e manda para a API. Roda em segundo plano e nunca dá erro na tela.
    /// </summary>
    public async Task RegistrarCelularAsync(bool forcar = false)
    {
#if ANDROID
        if (_celularRegistrado && !forcar) return;
        _celularRegistrado = true;

        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                var status = await MainThread.InvokeOnMainThreadAsync(
                    () => Permissions.RequestAsync<Permissions.PostNotifications>());

                if (status != PermissionStatus.Granted) return; // a pessoa não quis notificações
            }

            var tokenPush = await TokenFirebase.ObterAsync();
            var jwt = await ObterTokenAsync();
            if (string.IsNullOrWhiteSpace(tokenPush) || string.IsNullOrWhiteSpace(jwt)) return;

            // Header próprio: não mexe no Authorization compartilhado do HttpClient
            using var requisicao = new HttpRequestMessage(HttpMethod.Post, "api/dispositivos")
            {
                Content = JsonContent.Create(new { token = tokenPush, plataforma = "android" })
            };
            requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);

            using var resposta = await _http.SendAsync(requisicao);
            if (resposta.IsSuccessStatusCode)
                Preferences.Default.Set(PushTokenKey, tokenPush);
            else
                _celularRegistrado = false; // tenta de novo na próxima vez
        }
        catch (Exception ex)
        {
            _celularRegistrado = false;
            System.Diagnostics.Debug.WriteLine($"[PUSH] Falha ao registrar o celular: {ex.Message}");
        }
#else
        await Task.CompletedTask;
#endif
    }

    private void RemoverCelular(string? jwt)
    {
        _celularRegistrado = false;

        var tokenPush = Preferences.Default.Get<string?>(PushTokenKey, null);
        Preferences.Default.Remove(PushTokenKey);

        if (string.IsNullOrWhiteSpace(tokenPush) || string.IsNullOrWhiteSpace(jwt)) return;

        _ = Task.Run(async () =>
        {
            try
            {
                using var requisicao = new HttpRequestMessage(HttpMethod.Post, "api/dispositivos/remover")
                {
                    Content = JsonContent.Create(new { token = tokenPush })
                };
                requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
                using var resposta = await _http.SendAsync(requisicao);
            }
            catch { /* sem internet: o próximo login no celular reatribui o token */ }
        });
    }

    // ===== Perfil e conta =====

    public async Task<Leitor?> ObterPerfilAsync()
    {
        await AnexarTokenAsync();

        var resposta = await _http.GetAsync("api/leitores/perfil");

        return resposta.IsSuccessStatusCode
            ? await resposta.Content.ReadFromJsonAsync<Leitor>()
            : null;
    }

    public async Task<bool> AtualizarPerfilAsync(string nome, string? bio, string? estado)
    {
        await AnexarTokenAsync();

        var resposta = await _http.PutAsJsonAsync(
            "api/leitores/perfil",
            new AtualizarPerfilRequest { Nome = nome, Bio = bio, Estado = estado });

        return resposta.IsSuccessStatusCode;
    }
    public async Task<(bool sucesso, string? erro)> AlterarSenhaAsync(string senhaAtual, string novaSenha)
    {
        await AnexarTokenAsync();

        var resposta = await _http.PostAsJsonAsync(
            "api/auth/alterar-senha",
            new { senhaAtual, novaSenha });

        if (resposta.IsSuccessStatusCode)
            return (true, null);

        var erro = await resposta.Content.ReadFromJsonAsync<ErroResponse>();
        return (false, erro?.Erro ?? "Não foi possível alterar a senha.");
    }

    public async Task<(bool sucesso, string? erro)> AlterarEmailAsync(string novoEmail, string senhaAtual)
    {
        await AnexarTokenAsync();

        var resposta = await _http.PostAsJsonAsync(
            "api/auth/alterar-email",
            new { novoEmail, senhaAtual });

        if (resposta.IsSuccessStatusCode)
            return (true, null);

        var corpo = await resposta.Content.ReadAsStringAsync();
        return (false, ExtrairErro(resposta, corpo));
    }

    public async Task<bool> ExcluirContaAsync()
    {
        await AnexarTokenAsync();

        var resposta = await _http.DeleteAsync("api/leitores/conta");

        if (resposta.IsSuccessStatusCode)
            Logout();

        return resposta.IsSuccessStatusCode;
    }

    // ===== Upload de foto e banner =====

    private static string ObterMime(string nomeArquivo) =>
        Path.GetExtension(nomeArquivo).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

    private static string ExtrairErro(HttpResponseMessage resposta, string corpo)
    {
        try
        {
            var erro = JsonSerializer.Deserialize<ErroResponse>(corpo, OpcoesJson);
            if (!string.IsNullOrWhiteSpace(erro?.Erro)) return erro.Erro!;
        }
        catch (JsonException) { /* não era JSON */ }

        var resumo = corpo.Length > 350 ? corpo[..350] + "..." : corpo;
        return $"HTTP {(int)resposta.StatusCode}: {resumo}";
    }

    public async Task<(bool sucesso, string? url, string? erro)> AtualizarFotoAsync(FileResult foto)
    {
        await AnexarTokenAsync();

        using var content = new MultipartFormDataContent();
        await using var stream = await foto.OpenReadAsync();
        var fotoContent = new StreamContent(stream);
        fotoContent.Headers.ContentType = new MediaTypeHeaderValue(foto.ContentType ?? ObterMime(foto.FileName));
        content.Add(fotoContent, "foto", foto.FileName);

        var resposta = await _http.PostAsync("api/leitores/foto", content);
        var corpo = await resposta.Content.ReadAsStringAsync();

        if (!resposta.IsSuccessStatusCode)
            return (false, null, ExtrairErro(resposta, corpo));

        var dados = JsonSerializer.Deserialize<FotoResponse>(corpo, OpcoesJson);
        return (true, dados?.FotoUrl, null);
    }

    public async Task<(bool sucesso, string? url, string? erro)> AtualizarBannerAsync(FileResult arquivo)
    {
        await AnexarTokenAsync();

        using var content = new MultipartFormDataContent();
        await using var stream = await arquivo.OpenReadAsync();
        var conteudo = new StreamContent(stream);
        conteudo.Headers.ContentType = new MediaTypeHeaderValue(ObterMime(arquivo.FileName));
        content.Add(conteudo, "banner", arquivo.FileName);

        var resposta = await _http.PostAsync("api/leitores/banner", content);
        var corpo = await resposta.Content.ReadAsStringAsync();

        if (!resposta.IsSuccessStatusCode)
            return (false, null, ExtrairErro(resposta, corpo));

        var dados = JsonSerializer.Deserialize<BannerResponse>(corpo, OpcoesJson);
        return (true, dados?.BannerUrl, null);
    }

    public async Task<bool> RemoverBannerAsync()
    {
        await AnexarTokenAsync();
        var resposta = await _http.DeleteAsync("api/leitores/banner");
        return resposta.IsSuccessStatusCode;
    }

    // ===== Download de imagens =====

    /// <summary>Imagens da nossa API usam o HttpClient do app; as do Supabase usam um cliente limpo (sem token).</summary>
    public async Task<byte[]> BaixarBytesAsync(Uri endereco)
    {
        var mesmoServidor = _http.BaseAddress is not null && endereco.Host == _http.BaseAddress.Host;
        return await (mesmoServidor ? _http : _httpExterno).GetByteArrayAsync(endereco);
    }

    public async Task<ImageSource?> BaixarImagemAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var endereco))
            return null;

        try
        {
            var bytes = await BaixarBytesAsync(endereco);
            return ImageSource.FromStream(() => new MemoryStream(bytes));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[FOTO PERFIL] Falha ao baixar {url}: {ex.Message}");
            return null;
        }
    }

    /// <summary>Baixa e guarda em cache. Usa arquivo em vez de stream para o GIF animar no Android.</summary>
    public async Task<ImageSource?> BaixarImagemParaCacheAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var endereco))
            return null;

        try
        {
            // O servidor grava com nome GUID, então cada upload novo gera um arquivo de cache novo
            var caminho = Path.Combine(FileSystem.CacheDirectory, "banner_" + Path.GetFileName(endereco.LocalPath));

            if (!File.Exists(caminho))
            {
                var bytes = await BaixarBytesAsync(endereco);
                await File.WriteAllBytesAsync(caminho, bytes);
            }

            return ImageSource.FromFile(caminho);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[BANNER] Falha ao baixar {url}: {ex.Message}");
            return null;
        }
    }
}
