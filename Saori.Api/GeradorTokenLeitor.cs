using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Saori.Domain.Entities;

namespace Saori.Api;

/// <summary>
/// Gera o token do leitor igual ao login normal do AuthController (mesmas claims e validade).
/// Usado pelo login com Google/Facebook.
/// </summary>
public static class GeradorTokenLeitor
{
    public static string Gerar(IConfiguration config, Leitor leitor)
    {
        var jwtKey = config["Jwt:Key"]
            ?? throw new InvalidOperationException("Configuração 'Jwt:Key' não encontrada.");
        var jwtIssuer = config["Jwt:Issuer"]
            ?? throw new InvalidOperationException("Configuração 'Jwt:Issuer' não encontrada.");
        var jwtAudience = config["Jwt:Audience"]
            ?? throw new InvalidOperationException("Configuração 'Jwt:Audience' não encontrada.");

        if (!double.TryParse(config["Jwt:ExpiresInDays"], NumberStyles.Float, CultureInfo.InvariantCulture,
                out var diasExpiracao) || !double.IsFinite(diasExpiracao) || diasExpiracao <= 0)
        {
            throw new InvalidOperationException("Configuração 'Jwt:ExpiresInDays' deve ser um número positivo.");
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, leitor.IdLeitor.ToString(CultureInfo.InvariantCulture)),
            new Claim(ClaimTypes.Email, leitor.Email),
            new Claim(ClaimTypes.Name, leitor.Nome)
        };

        var credenciais = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddDays(diasExpiracao),
            signingCredentials: credenciais);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
