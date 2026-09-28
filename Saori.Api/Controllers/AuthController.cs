using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;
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
        var emailNormalizado = dto.Email.Trim().ToLower();

        if (string.IsNullOrWhiteSpace(dto.Nome) || dto.Nome.Length < 3)
            return BadRequest(new { erro = "Nome deve ter no mínimo 3 caracteres." });

        if (string.IsNullOrWhiteSpace(dto.Senha) || dto.Senha.Length < 6)
            return BadRequest(new { erro = "Senha deve ter no mínimo 6 caracteres." });

        var jaExiste = await _db.Leitores.AnyAsync(l => l.Email == emailNormalizado);
        if (jaExiste)
            return Conflict(new { erro = "Este e-mail já está cadastrado." });

        var leitor = new Leitor
        {
            Nome = dto.Nome.Trim(),
            Email = emailNormalizado,
            Senha = BCrypt.Net.BCrypt.HashPassword(dto.Senha), // guarda o HASH, nunca a senha em texto puro
        };

        _db.Leitores.Add(leitor);

        await _db.SaveChangesAsync();

        // Toda conta precisa de uma ListaDesejos própria desde a criação
        _db.ListasDesejos.Add(new ListaDesejos
        {
            DataCriacao = DateTime.UtcNow,
            LeitorId = leitor.IdLeitor
        });


        await _db.SaveChangesAsync();

        return StatusCode(201, new { mensagem = "Conta criada com sucesso!" });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto dto)
    {
        var emailNormalizado = dto.Email.Trim().ToLower();
        var leitor = await _db.Leitores.FirstOrDefaultAsync(l => l.Email == emailNormalizado);

        if (leitor is null || !BCrypt.Net.BCrypt.Verify(dto.Senha, leitor.Senha))
            return Unauthorized(new { erro = "E-mail ou senha incorretos." });

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, leitor.IdLeitor.ToString()),
            new Claim(ClaimTypes.Email, leitor.Email),
            new Claim(ClaimTypes.Name, leitor.Nome)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(double.Parse(_config["Jwt:ExpiresInDays"]!)),
            signingCredentials: creds
        );

        return Ok(new LoginResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            Leitor = new LeitorDto
            {
                IdLeitor = leitor.IdLeitor,
                Nome = leitor.Nome,
                Email = leitor.Email
            }
        });
    }

    [Authorize]
    [HttpPost("alterar-senha")]
    public async Task<IActionResult> AlterarSenha(AlterarSenhaRequestDto dto)
    {
        var meuId = int.Parse(User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier)!);
        var leitor = await _db.Leitores.FindAsync(meuId);
        if (leitor is null) return NotFound();

        if (!BCrypt.Net.BCrypt.Verify(dto.SenhaAtual, leitor.Senha))
            return BadRequest(new { erro = "Senha atual incorreta." });

        if (dto.NovaSenha.Length < 6)
            return BadRequest(new { erro = "A nova senha deve ter no mínimo 6 caracteres." });

        leitor.Senha = BCrypt.Net.BCrypt.HashPassword(dto.NovaSenha);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}