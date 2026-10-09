using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/admin/bibliotecas")]
[Authorize]
public class AdminBibliotecasController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public AdminBibliotecasController(SaoriDbContext db) => _db = db;

    // O token de uma biblioteca não tem a claim de leitor, então nunca passa por aqui
    private async Task<bool> EhAdminAsync()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out var id)
            && await _db.Leitores.AnyAsync(l => l.IdLeitor == id && l.EhAdmin);
    }

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? status = "Pendente")
    {
        if (!await EhAdminAsync()) return Forbid();

        var itens = await (from c in _db.ContasBiblioteca
                           join p in _db.PontosTroca on c.PontoTrocaId equals p.IdTroca
                           where status == null || c.Status == status
                           orderby c.DataCriacao descending
                           select new AdminBibliotecaDto
                           {
                               IdConta = c.IdConta,
                               DataCriacao = c.DataCriacao,
                               Email = c.Email,
                               Status = c.Status,
                               MotivoRecusa = c.MotivoRecusa,
                               Responsavel = c.Responsavel,
                               Nome = p.Nome,
                               Endereco = p.Endereco,
                               Tipo = p.Tipo,
                               Telefone = p.Telefone,
                               Descricao = p.Descricao,
                               HorarioFuncionamento = p.HorarioFuncionamento,
                               FotoUrl = p.FotoUrl
                           }).ToListAsync();

        foreach (var i in itens) i.FotoUrl = Request.Absoluta(i.FotoUrl);
        return Ok(itens);
    }

    [HttpPost("{id}/aprovar")]
    public async Task<IActionResult> Aprovar(int id)
    {
        if (!await EhAdminAsync()) return Forbid();

        var conta = await _db.ContasBiblioteca.FindAsync(id);
        if (conta is null) return NotFound();

        var ponto = await _db.PontosTroca.FindAsync(conta.PontoTrocaId);
        if (ponto is null) return NotFound();

        conta.Status = "Aprovada";
        conta.MotivoRecusa = null;
        ponto.Ativo = true;
        ponto.Origem = "Parceira";

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id}/recusar")]
    public async Task<IActionResult> Recusar(int id, RecusarBibliotecaRequestDto dto)
    {
        if (!await EhAdminAsync()) return Forbid();

        if (string.IsNullOrWhiteSpace(dto.Motivo))
            return BadRequest(new { erro = "Informe o motivo da recusa." });

        var conta = await _db.ContasBiblioteca.FindAsync(id);
        if (conta is null) return NotFound();

        var ponto = await _db.PontosTroca.FindAsync(conta.PontoTrocaId);
        if (ponto is null) return NotFound();

        conta.Status = "Recusada";
        conta.MotivoRecusa = dto.Motivo.Trim();
        ponto.Ativo = false;

        await _db.SaveChangesAsync();
        return NoContent();
    }
}