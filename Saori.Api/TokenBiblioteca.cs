using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Saori.Api;

public static class TokenBiblioteca
{
    public static string Gerar(IConfiguration config, int idConta)
    {
        var jwtKey = config["Jwt:Key"]
            ?? throw new InvalidOperationException("Configuração 'Jwt:Key' não encontrada.");
        var jwtIssuer = config["Jwt:Issuer"]
            ?? throw new InvalidOperationException("Configuração 'Jwt:Issuer' não encontrada.");
        var jwtAudience = config["Jwt:Audience"]
            ?? throw new InvalidOperationException("Configuração 'Jwt:Audience' não encontrada.");

        if (!double.TryParse(config["Jwt:ExpiresInDays"], NumberStyles.Float,
                CultureInfo.InvariantCulture, out var dias) || !double.IsFinite(dias) || dias <= 0)
        {
            throw new InvalidOperationException(
                "Configuração 'Jwt:ExpiresInDays' deve ser um número positivo.");
        }

        // Mesma forma de montar a chave do AuthController (UTF-8)
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

        // Claim própria: o token da biblioteca NUNCA carrega a claim de leitor (NameIdentifier)
        var claims = new[]
        {
            new Claim("biblioteca_id", idConta.ToString(CultureInfo.InvariantCulture))
        };

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddDays(dias),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}