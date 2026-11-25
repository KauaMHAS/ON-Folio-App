using System.Net.Mail;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

// Fica separado do AuthController, mas usa o mesmo prefixo: POST api/auth/alterar-email
[ApiController]
[Route("api/auth")]
[Authorize]
public class AlterarEmailController : ControllerBase
{
    private readonly SaoriDbContext _db;

    public AlterarEmailController(SaoriDbContext db) => _db = db;

    [HttpPost("alterar-email")]
    public async Task<IActionResult> AlterarEmail(AlterarEmailRequestDto dto)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var meuId))
            return Unauthorized();

        var leitor = await _db.Leitores.FindAsync(meuId);
        if (leitor is null)
            return NotFound();

        // Mesma regra do cadastro e do login: e-mail sempre sem espaços e em minúsculas
        var novoEmail = (dto.NovoEmail ?? string.Empty).Trim().ToLowerInvariant();

        if (!MailAddress.TryCreate(novoEmail, out var endereco) || endereco.Address != novoEmail)
            return BadRequest(new { erro = "Digite um e-mail válido." });

        // 400 (e não 401) para o app não achar que a sessão expirou
        if (string.IsNullOrWhiteSpace(dto.SenhaAtual) ||
            !BCrypt.Net.BCrypt.Verify(dto.SenhaAtual, leitor.Senha))
            return BadRequest(new { erro = "Senha atual incorreta." });

        if (novoEmail == leitor.Email)
            return BadRequest(new { erro = "Esse já é o e-mail da sua conta." });

        if (await _db.Leitores.AnyAsync(l => l.Email == novoEmail && l.IdLeitor != meuId))
            return Conflict(new { erro = "Já existe uma conta com esse e-mail." });

        leitor.Email = novoEmail;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Se o banco tiver índice único no e-mail e duas pessoas tentarem ao mesmo tempo
            return Conflict(new { erro = "Já existe uma conta com esse e-mail." });
        }

        return Ok(new { email = leitor.Email });
    }
}
