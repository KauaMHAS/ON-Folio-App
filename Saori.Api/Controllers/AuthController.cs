using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly SaoriDbContext _db;
    private readonly IConfiguration _config;

    public AuthController(SaoriDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    [HttpPost("cadastro")]
    public async Task<IActionResult> Cadastro(CadastroRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email))
            return BadRequest(new { erro = "Informe o e-mail." });

        if (string.IsNullOrWhiteSpace(dto.Nome) ||
            dto.Nome.Trim().Length < 3)
        {
            return BadRequest(new
            {
                erro = "Nome deve ter no mínimo 3 caracteres."
            });
        }
        var estado = Estados.Normalizar(dto.Estado);
        if (estado is null)
            return BadRequest(new { erro = "Selecione o estado onde você mora." });

        if (string.IsNullOrWhiteSpace(dto.Senha) ||
            dto.Senha.Length < 6)
        {
            return BadRequest(new
            {
                erro = "Senha deve ter no mínimo 6 caracteres."
            });
        }

        var emailNormalizado = dto.Email.Trim().ToLowerInvariant();

        var jaExiste = await _db.Leitores
            .AnyAsync(l => l.Email == emailNormalizado);

        if (jaExiste)
            return Conflict(new { erro = "Este e-mail já está cadastrado." });

        var leitor = new Leitor
        {
            Nome = dto.Nome.Trim(),
            Email = emailNormalizado,
            Senha = BCrypt.Net.BCrypt.HashPassword(dto.Senha),
            Estado = estado,
        };

        await using var transacao =
            await _db.Database.BeginTransactionAsync();

        _db.Leitores.Add(leitor);
        await _db.SaveChangesAsync();

        _db.ListasDesejos.Add(new ListaDesejos
        {
            DataCriacao = DateTime.UtcNow,
            LeitorId = leitor.IdLeitor
        });

        await _db.SaveChangesAsync();
        await transacao.CommitAsync();

        return StatusCode(201, new
        {
            mensagem = "Conta criada com sucesso!"
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) ||
            string.IsNullOrWhiteSpace(dto.Senha))
        {
            return Unauthorized(new
            {
                erro = "E-mail ou senha incorretos."
            });
        }

        var emailNormalizado = dto.Email.Trim().ToLowerInvariant();

        var leitor = await _db.Leitores
            .FirstOrDefaultAsync(l => l.Email == emailNormalizado);

        if (leitor is null ||
            !BCrypt.Net.BCrypt.Verify(dto.Senha, leitor.Senha))
        {
            return Unauthorized(new
            {
                erro = "E-mail ou senha incorretos."
            });
        }

        var jwtKey = _config["Jwt:Key"]
            ?? throw new InvalidOperationException(
                "Configuração 'Jwt:Key' não encontrada.");

        var jwtIssuer = _config["Jwt:Issuer"]
            ?? throw new InvalidOperationException(
                "Configuração 'Jwt:Issuer' não encontrada.");

        var jwtAudience = _config["Jwt:Audience"]
            ?? throw new InvalidOperationException(
                "Configuração 'Jwt:Audience' não encontrada.");

        if (!double.TryParse(
                _config["Jwt:ExpiresInDays"],
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var diasExpiracao) ||
            !double.IsFinite(diasExpiracao) ||
            diasExpiracao <= 0)
        {
            throw new InvalidOperationException(
                "Configuração 'Jwt:ExpiresInDays' deve ser um número positivo.");
        }

        var claims = new[]
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                leitor.IdLeitor.ToString(CultureInfo.InvariantCulture)),
            new Claim(ClaimTypes.Email, leitor.Email),
            new Claim(ClaimTypes.Name, leitor.Nome)
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey));

        var credenciais = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddDays(diasExpiracao),
            signingCredentials: credenciais
        );

        return Ok(new LoginResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Leitor = new LeitorDto
            {
                IdLeitor = leitor.IdLeitor,
                Nome = leitor.Nome,
                Email = leitor.Email,
                EhAdmin = leitor.EhAdmin
            }
        });
    }

    [Authorize]
    [HttpPost("alterar-senha")]
    public async Task<IActionResult> AlterarSenha(
        AlterarSenhaRequestDto dto)
    {
        var identificador = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(identificador, out var meuId))
            return Unauthorized();

        var leitor = await _db.Leitores.FindAsync(meuId);

        if (leitor is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(dto.SenhaAtual) ||
            !BCrypt.Net.BCrypt.Verify(dto.SenhaAtual, leitor.Senha))
        {
            return BadRequest(new
            {
                erro = "Senha atual incorreta."
            });
        }

        if (string.IsNullOrWhiteSpace(dto.NovaSenha) ||
            dto.NovaSenha.Length < 6)
        {
            return BadRequest(new
            {
                erro = "A nova senha deve ter no mínimo 6 caracteres."
            });
        }

        leitor.Senha = BCrypt.Net.BCrypt.HashPassword(dto.NovaSenha);

        await _db.SaveChangesAsync();

        return NoContent();
    }
}