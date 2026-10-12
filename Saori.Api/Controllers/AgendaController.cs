using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

// A biblioteca só VÊ a agenda: encontros aceitos marcados no ponto dela.
[ApiController]
[Route("api/biblioteca/agenda")]
[Authorize(Policy = "Biblioteca")]
public class AgendaController : ControllerBase
{
    private readonly SaoriDbContext _db;
    public AgendaController(SaoriDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] bool passados = false)
    {
        if (!int.TryParse(User.FindFirstValue("biblioteca_id"), out var idConta))
            return Unauthorized();

        var conta = await _db.ContasBiblioteca.FirstOrDefaultAsync(c => c.IdConta == idConta);
        if (conta is null) return Unauthorized();

        // Antes da aprovação não existe ponto ativo, então a agenda é vazia
        if (conta.Status != "Aprovada") return Ok(Array.Empty<AgendaItemDto>());

        // Um encontro que começou há pouco ainda conta como "próximo"
        var limite = DateTime.UtcNow.AddHours(-2);

        var consulta = _db.Encontros.Where(e =>
            e.PontoTrocaId == conta.PontoTrocaId &&
            e.Status == "Aceito" &&
            e.Match.Status == "Aceito");

        var ordenada = passados
            ? consulta.Where(e => e.DataHora < limite).OrderByDescending(e => e.DataHora)
            : consulta.Where(e => e.DataHora >= limite).OrderBy(e => e.DataHora);

        var itens = await ordenada
            .Take(200)
            .Select(e => new AgendaItemDto
            {
                IdEncontro = e.IdEncontro,
                DataHora = e.DataHora,
                LeitorANome = e.Match.LeitorA.Nome,
                LivroATitulo = e.Match.LivroA.Titulo,
                LeitorBNome = e.Match.LeitorB.Nome,
                LivroBTitulo = e.Match.LivroB.Titulo,
                TrocaConcluida = e.Match.DataConclusao != null
            })
            .ToListAsync();

        return Ok(itens);
    }
}