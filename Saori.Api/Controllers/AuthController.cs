using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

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

        var jaExiste = await _db.Usuarios.AnyAsync(u => u.Email == emailNormalizado);
        if (jaExiste)
            return Conflict(new { erro = "Este e-mail já está cadastrado." });

        var usuario = new Usuario
        {
            Nome = dto.Nome.Trim(),
            Email = emailNormalizado,
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(dto.Senha),
            Cidade = dto.Cidade
        };

        _db.Usuarios.Add(usuario);
        await _db.SaveChangesAsync();

        return StatusCode(201, new { mensagem = "Conta criada com sucesso!" });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto dto)
    {
        var emailNormalizado = dto.Email.Trim().ToLower();
        var usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email == emailNormalizado);

        if (usuario is null || !BCrypt.Net.BCrypt.Verify(dto.Senha, usuario.SenhaHash))
            return Unauthorized(new { erro = "E-mail ou senha incorretos." });

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Email, usuario.Email),
            new Claim(ClaimTypes.Name, usuario.Nome)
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
            Usuario = new UsuarioDto
            {
                Id = usuario.Id,
                Nome = usuario.Nome,
                Email = usuario.Email,
                Cidade = usuario.Cidade,
                DataCadastro = usuario.DataCadastro
            }
        });
    }
}