using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

/// <summary>
/// Login com Google e Facebook pelo app.
/// O app abre o navegador em  GET api/auth/externo/google  (ou /facebook).
/// 1ª passagem: manda para a tela do Google/Facebook.
/// 2ª passagem (depois do login lá): acha ou cria o leitor e devolve o token para
/// o app pelo endereço saori://login#token=...
/// </summary>
[ApiController]
[Route("api/auth/externo")]
[AllowAnonymous]
public class LoginSocialController : ControllerBase
{
    public const string EsquemaExterno = "Externo";
    public const string ClaimFoto = "urn:saori:foto"; // preenchido no Program.cs (Google e Facebook)
    private const long TamanhoMaximoFoto = 5 * 1024 * 1024; // 5 MB
    private const string RetornoApp = "saori://login";

    private static readonly Dictionary<string, string> Provedores = new(StringComparer.OrdinalIgnoreCase)
    {
        ["google"] = "Google",
        ["facebook"] = "Facebook"
    };

    private readonly SaoriDbContext _db;
    private readonly IConfiguration _config;
    private readonly IAuthenticationSchemeProvider _esquemas;
    private readonly SupabaseStorageService _storage;
    private readonly IHttpClientFactory _httpFactory;
    private readonly ILogger<LoginSocialController> _log;

    public LoginSocialController(SaoriDbContext db, IConfiguration config, IAuthenticationSchemeProvider esquemas,
        SupabaseStorageService storage, IHttpClientFactory httpFactory, ILogger<LoginSocialController> log)
    {
        _db = db;
        _config = config;
        _esquemas = esquemas;
        _storage = storage;
        _httpFactory = httpFactory;
        _log = log;
    }

    [HttpGet("{provedor}")]
    public async Task<IActionResult> Entrar(string provedor)
    {
        if (!Provedores.TryGetValue(provedor, out var esquema))
            return VoltarParaApp(erro: "Forma de login desconhecida.");

        // Sem ClientId/AppId configurados, o provedor não é registrado no Program.cs
        if (await _esquemas.GetSchemeAsync(esquema) is null)
            return VoltarParaApp(erro: $"O login com {esquema} ainda não está configurado.");

        var resultado = await HttpContext.AuthenticateAsync(EsquemaExterno);

        if (!resultado.Succeeded || resultado.Principal is null)
        {
            // 1ª passagem: vai para o Google/Facebook e volta para este mesmo endereço
            var propriedades = new AuthenticationProperties
            {
                RedirectUri = Url.Action(nameof(Entrar), new { provedor })
            };
            return Challenge(propriedades, esquema);
        }

        // 2ª passagem: já voltou do Google/Facebook
        var principal = resultado.Principal;
        await HttpContext.SignOutAsync(EsquemaExterno); // o cookie só serve para esta volta

        var email = principal.FindFirstValue(ClaimTypes.Email)?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
            return VoltarParaApp(erro: $"Sua conta do {esquema} não informou um e-mail. Use outra forma de login.");

        var leitor = await _db.Leitores.FirstOrDefaultAsync(l => l.Email == email);
        var contaNova = leitor is null;

        if (leitor is null)
        {
            leitor = new Leitor
            {
                Nome = NomeValido(principal.FindFirstValue(ClaimTypes.Name)
                                  ?? principal.FindFirstValue(ClaimTypes.GivenName)),
                Email = email,
                // Conta criada pelo Google/Facebook não tem senha: guarda uma aleatória que ninguém sabe
                Senha = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N"))
            };

            await using var transacao = await _db.Database.BeginTransactionAsync();

            _db.Leitores.Add(leitor);
            await _db.SaveChangesAsync();

            _db.ListasDesejos.Add(new ListaDesejos
            {
                DataCriacao = DateTime.UtcNow,
                LeitorId = leitor.IdLeitor
            });
            await _db.SaveChangesAsync();

            await transacao.CommitAsync();
        }

        // Foto do Google/Facebook: só entra se o leitor ainda não tem foto
        // (não troca uma foto que a pessoa escolheu no app)
        if (string.IsNullOrEmpty(leitor.FotoUrl))
        {
            var fotoUrl = await CopiarFotoAsync(principal.FindFirstValue(ClaimFoto));
            if (fotoUrl is not null)
            {
                leitor.FotoUrl = fotoUrl;
                await _db.SaveChangesAsync();
            }
        }

        var token = GeradorTokenLeitor.Gerar(_config, leitor);
        var completarPerfil = string.IsNullOrEmpty(leitor.Estado);

        return VoltarParaApp(token: token, novo: contaNova, completarPerfil: completarPerfil);
    }

    /// <summary>
    /// Baixa a foto do Google/Facebook e guarda uma cópia no Supabase (o link de lá pode expirar).
    /// Qualquer problema só faz a conta ficar sem foto: o login nunca falha por causa disso.
    /// </summary>
    private async Task<string?> CopiarFotoAsync(string? urlFoto)
    {
        if (string.IsNullOrWhiteSpace(urlFoto) ||
            !Uri.TryCreate(urlFoto, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !HostPermitido(uri.Host))
            return null;

        // Google manda a foto pequena (96 px); pede uma maior
        if (uri.Host.EndsWith("googleusercontent.com", StringComparison.OrdinalIgnoreCase) &&
            System.Text.RegularExpressions.Regex.IsMatch(urlFoto, @"=s\d+(-c)?$"))
        {
            urlFoto = System.Text.RegularExpressions.Regex.Replace(urlFoto, @"=s\d+(-c)?$", "=s400-c");
        }

        try
        {
            var http = _httpFactory.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(10);

            using var resposta = await http.GetAsync(urlFoto, HttpCompletionOption.ResponseHeadersRead);
            if (!resposta.IsSuccessStatusCode) return null;

            var tipo = resposta.Content.Headers.ContentType?.MediaType ?? "";
            var extensao = tipo switch
            {
                "image/jpeg" => ".jpg",
                "image/png" => ".png",
                "image/webp" => ".webp",
                _ => null
            };
            if (extensao is null) return null;
            if (resposta.Content.Headers.ContentLength > TamanhoMaximoFoto) return null;

            var bytes = await resposta.Content.ReadAsByteArrayAsync();
            if (bytes.Length == 0 || bytes.Length > TamanhoMaximoFoto) return null;

            using var stream = new MemoryStream(bytes);
            var arquivo = new FormFile(stream, 0, bytes.Length, "foto", "foto" + extensao)
            {
                Headers = new HeaderDictionary(),
                ContentType = tipo
            };
            return await _storage.UploadAsync(arquivo, "perfis");
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Não foi possível copiar a foto do login social.");
            return null;
        }
    }

    // Só baixa de endereços do Google e do Facebook
    private static bool HostPermitido(string host) =>
        host.EndsWith(".googleusercontent.com", StringComparison.OrdinalIgnoreCase) ||
        host.EndsWith(".fbcdn.net", StringComparison.OrdinalIgnoreCase) ||
        host.EndsWith(".fbsbx.com", StringComparison.OrdinalIgnoreCase) ||
        host.Equals("graph.facebook.com", StringComparison.OrdinalIgnoreCase);

    // O app lê os dados depois do "#" (não vão para logs de servidor)
    private RedirectResult VoltarParaApp(string? token = null, string? erro = null,
        bool novo = false, bool completarPerfil = false)
    {
        var partes = new List<string>();
        if (token is not null) partes.Add("token=" + Uri.EscapeDataString(token));
        if (erro is not null) partes.Add("erro=" + Uri.EscapeDataString(erro));
        if (novo) partes.Add("novo=1");
        if (completarPerfil) partes.Add("completar=1");

        return Redirect($"{RetornoApp}#{string.Join("&", partes)}");
    }

    private static string NomeValido(string? nome)
    {
        nome = nome?.Trim() ?? string.Empty;
        if (nome.Length < 3) nome = "Leitor Saori";
        return nome.Length > 30 ? nome[..30].Trim() : nome; // mesmo limite do Editar perfil
    }
}
