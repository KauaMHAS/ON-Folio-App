using System.Net.Mail;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Saori.Api.DTOs;
using Saori.Domain.Entities;
using Saori.Infrastructure.Data;

namespace Saori.Api.Controllers;

[ApiController]
[Route("api/biblioteca")]
public class BibliotecaController : ControllerBase
{
    private static readonly string[] Tipos = { "Biblioteca", "Escola", "Outro" };
    private static readonly string[] ExtensoesFoto = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly SaoriDbContext _db;
    private readonly SupabaseStorageService _storage;
    private readonly IConfiguration _config;

    public BibliotecaController(SaoriDbContext db, SupabaseStorageService storage, IConfiguration config)
    {
        _db = db;
        _storage = storage;
        _config = config;
    }

    private int ContaIdAtual => int.Parse(User.FindFirstValue("biblioteca_id")!);

    private static string? ValidarDados(string nome, string endereco, string estado, string tipo, string responsavel)
    {
        if (nome.Trim().Length < 3) return "Informe o nome do local (mínimo 3 letras).";
        if (endereco.Trim().Length < 8) return "Informe o endereço completo.";
        if (Estados.Normalizar(estado) is null) return "Selecione o estado.";
        if (!Tipos.Contains(tipo)) return "Tipo inválido.";
        if (responsavel.Trim().Length < 3) return "Informe o nome do responsável.";
        return null;
    }

    private static string? ValidarFoto(IFormFile? foto)
    {
        if (foto is null || foto.Length == 0) return null;
        if (foto.Length > 5 * 1024 * 1024) return "A foto deve ter no máximo 5 MB.";

        var ext = Path.GetExtension(foto.FileName).ToLowerInvariant();
        if (!ExtensoesFoto.Contains(ext) || !foto.ContentType.StartsWith("image/"))
            return "Use uma foto JPG, PNG ou WEBP.";
        return null;
    }

    [HttpPost("cadastro")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Cadastrar([FromForm] CadastroBibliotecaRequestDto dto)
    {
        var erro = ValidarDados(dto.Nome, dto.Endereco, dto.Estado, dto.Tipo, dto.Responsavel) ?? ValidarFoto(dto.Foto);
        if (erro is not null) return BadRequest(new { erro });

        if (!MailAddress.TryCreate(dto.Email.Trim(), out _))
            return BadRequest(new { erro = "E-mail inválido." });
        if (dto.Senha.Length < 8)
            return BadRequest(new { erro = "A senha deve ter no mínimo 8 caracteres." });

        var email = dto.Email.Trim().ToLowerInvariant();
        var nome = dto.Nome.Trim();
        var endereco = dto.Endereco.Trim();
        var estado = Estados.Normalizar(dto.Estado)!;

        if (await _db.ContasBiblioteca.AnyAsync(c => c.Email == email))
            return Conflict(new { erro = "Já existe um cadastro com esse e-mail." });

        if (await _db.PontosTroca.AnyAsync(p => p.Nome.ToLower() == nome.ToLower() && p.Endereco.ToLower() == endereco.ToLower()))
            return Conflict(new { erro = "Esse local já está cadastrado." });

        string? fotoUrl = null;
        if (dto.Foto is { Length: > 0 })
        {
            try { fotoUrl = await _storage.UploadAsync(dto.Foto, "bibliotecas"); }
            catch (Exception ex) { return StatusCode(502, new { erro = $"Não foi possível enviar a foto: {ex.Message}" }); }
        }

        try
        {
            await using var transacao = await _db.Database.BeginTransactionAsync();

            var instituicao = new Instituicao
            {
                Nome = nome,
                Endereco = endereco,
                Tipo = dto.Tipo,
                Telefone = dto.Telefone?.Trim(),
                HorarioFuncionamento = dto.HorarioFuncionamento?.Trim()
            };
            _db.Instituicoes.Add(instituicao);
            await _db.SaveChangesAsync();

            // Nasce inativo: só aparece no app depois que um administrador aprovar
            var ponto = new PontoTroca
            {
                Nome = nome,
                Endereco = endereco,
                Estado = estado,
                Tipo = dto.Tipo,
                Descricao = dto.Descricao?.Trim(),
                HorarioFuncionamento = dto.HorarioFuncionamento?.Trim(),
                Telefone = dto.Telefone?.Trim(),
                FotoUrl = fotoUrl,
                Ativo = false,
                Origem = "Parceira",
                InstituicaoId = instituicao.IdInstituicao
            };
            _db.PontosTroca.Add(ponto);
            await _db.SaveChangesAsync();

            var conta = new ContaBiblioteca
            {
                Email = email,
                Senha = BCrypt.Net.BCrypt.HashPassword(dto.Senha),
                Responsavel = dto.Responsavel.Trim(),
                Status = "Pendente",
                DataCriacao = DateTime.UtcNow,
                InstituicaoId = instituicao.IdInstituicao,
                PontoTrocaId = ponto.IdTroca
            };
            _db.ContasBiblioteca.Add(conta);
            await _db.SaveChangesAsync();

            await transacao.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await _storage.ApagarAsync(fotoUrl); // não deixa foto órfã
            return Conflict(new { erro = "Não foi possível concluir o cadastro. Verifique se o e-mail já foi usado." });
        }

        return StatusCode(201, new { mensagem = "Cadastro enviado! Aguarde a aprovação da equipe do Saori." });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginBibliotecaRequestDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var conta = await _db.ContasBiblioteca.FirstOrDefaultAsync(c => c.Email == email);

        // Mesma mensagem para e-mail inexistente e senha errada
        if (conta is null || !BCrypt.Net.BCrypt.Verify(dto.Senha, conta.Senha))
            return Unauthorized(new { erro = "E-mail ou senha inválidos." });

        return Ok(new { token = TokenBiblioteca.Gerar(_config, conta.IdConta), status = conta.Status });
    }

    [HttpGet("meu-cadastro")]
    [Authorize(Policy = "Biblioteca")]
    public async Task<IActionResult> MeuCadastro()
    {
        var conta = await _db.ContasBiblioteca.FindAsync(ContaIdAtual);
        if (conta is null) return NotFound();

        var ponto = await _db.PontosTroca.FindAsync(conta.PontoTrocaId);
        if (ponto is null) return NotFound();

        return Ok(new MinhaBibliotecaDto
        {
            Email = conta.Email,
            Status = conta.Status,
            MotivoRecusa = conta.MotivoRecusa,
            Nome = ponto.Nome,
            Endereco = ponto.Endereco,
            Estado = ponto.Estado,
            Tipo = ponto.Tipo,
            Telefone = ponto.Telefone,
            Responsavel = conta.Responsavel,
            Descricao = ponto.Descricao,
            HorarioFuncionamento = ponto.HorarioFuncionamento,
            FotoUrl = Request.Absoluta(ponto.FotoUrl)
        });
    }

    [HttpPut("meu-cadastro")]
    [Authorize(Policy = "Biblioteca")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Atualizar([FromForm] AtualizarBibliotecaRequestDto dto)
    {
        var erro = ValidarDados(dto.Nome, dto.Endereco, dto.Estado, dto.Tipo, dto.Responsavel) ?? ValidarFoto(dto.Foto);
        if (erro is not null) return BadRequest(new { erro });

        var conta = await _db.ContasBiblioteca.FindAsync(ContaIdAtual);
        if (conta is null) return NotFound();

        var ponto = await _db.PontosTroca.FindAsync(conta.PontoTrocaId);
        if (ponto is null) return NotFound();

        var nome = dto.Nome.Trim();
        var endereco = dto.Endereco.Trim();
        var estado = Estados.Normalizar(dto.Estado)!;

        // Mudar o nome, o endereço ou o estado de um local aprovado exige uma nova aprovação
        var mudouLocal = !string.Equals(ponto.Nome, nome, StringComparison.Ordinal)
                      || !string.Equals(ponto.Endereco, endereco, StringComparison.Ordinal)
                      || !string.Equals(ponto.Estado, estado, StringComparison.Ordinal);
        if (mudouLocal && conta.Status == "Aprovada")
        {
            conta.Status = "Pendente";
            conta.MotivoRecusa = null;
            ponto.Ativo = false;
        }
        else if (conta.Status == "Recusada")
        {
            conta.Status = "Pendente"; // reenviou depois de corrigir
            conta.MotivoRecusa = null;
        }

        ponto.Nome = nome;
        ponto.Endereco = endereco;
        ponto.Estado = estado;
        ponto.Tipo = dto.Tipo;
        ponto.Telefone = dto.Telefone?.Trim();
        ponto.Descricao = dto.Descricao?.Trim();
        ponto.HorarioFuncionamento = dto.HorarioFuncionamento?.Trim();
        conta.Responsavel = dto.Responsavel.Trim();

        string? fotoAntiga = null;
        if (dto.Foto is { Length: > 0 })
        {
            try
            {
                var novaUrl = await _storage.UploadAsync(dto.Foto, "bibliotecas");
                fotoAntiga = ponto.FotoUrl;
                ponto.FotoUrl = novaUrl;
            }
            catch (Exception ex) { return StatusCode(502, new { erro = $"Não foi possível enviar a foto: {ex.Message}" }); }
        }

        await _db.SaveChangesAsync();
        await _storage.ApagarAsync(fotoAntiga);

        return Ok(new { status = conta.Status });
    }
}