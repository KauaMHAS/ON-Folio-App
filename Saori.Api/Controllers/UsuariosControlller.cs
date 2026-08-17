using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Saori.Api.DTOs;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize] // exige token JWT válido em TODAS as rotas deste controller
public class UsuariosController : ControllerBase
{
    private readonly SaoriDbContext _db;

    public UsuariosController(SaoriDbContext db) => _db = db;

    // Lê o Id do usuário direto do token — não é possível "forjar" outro Id,
    // porque o token é assinado digitalmente pelo servidor
    private int UsuarioIdAtual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("perfil")]
    public async Task<IActionResult> ObterPerfil()
    {
        var usuario = await _db.Usuarios.FindAsync(UsuarioIdAtual);
        if (usuario is null) return NotFound();

        return Ok(new UsuarioDto
        {
            Id = usuario.Id,
            Nome = usuario.Nome,
            Email = usuario.Email,
            Cidade = usuario.Cidade,
            DataCadastro = usuario.DataCadastro
        });
    }

    [HttpPut("perfil")]
    public async Task<IActionResult> AtualizarPerfil(AtualizarPerfilRequestDto dto)
    {
        var usuario = await _db.Usuarios.FindAsync(UsuarioIdAtual);
        if (usuario is null) return NotFound();

        if (string.IsNullOrWhiteSpace(dto.Nome) || dto.Nome.Length < 3)
            return BadRequest(new { erro = "Nome deve ter no mínimo 3 caracteres." });

        usuario.Nome = dto.Nome.Trim();
        usuario.Cidade = dto.Cidade;

        await _db.SaveChangesAsync();
        return NoContent();
    }
}