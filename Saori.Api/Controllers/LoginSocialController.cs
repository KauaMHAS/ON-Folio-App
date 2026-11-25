using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    private const string RetornoApp = "saori://login";

    private static readonly Dictionary<string, string> Provedores = new(StringComparer.OrdinalIgnoreCase)
    {
        ["google"] = "Google",
        ["facebook"] = "Facebook"
    };

    private readonly SaoriDbContext _db;
    private readonly IConfiguration _config;
    private readonly IAuthenticationSchemeProvider _esquemas;

    public LoginSocialController(SaoriDbContext db, IConfiguration config, IAuthenticationSchemeProvider esquemas)
    {
        _db = db;
        _config = config;
        _esquemas = esquemas;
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

        var token = GeradorTokenLeitor.Gerar(_config, leitor);
        var completarPerfil = string.IsNullOrEmpty(leitor.Estado);

        return VoltarParaApp(token: token, novo: contaNova, completarPerfil: completarPerfil);
    }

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
