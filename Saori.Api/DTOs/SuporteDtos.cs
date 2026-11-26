using Microsoft.AspNetCore.Http;

namespace Saori.Api.DTOs;

// ===== Suporte técnico: o que a API devolve =====

public class MensagemSuporteDto
{
    public int IdMensagem { get; set; }
    public string Texto { get; set; } = string.Empty;
    public bool DoSuporte { get; set; }
    public DateTime DataEnvio { get; set; }
}

/// <summary>Item da lista "Meus chamados" (app).</summary>
public class ChamadoResumoDto
{
    public int IdChamado { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public string Assunto { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime DataCriacao { get; set; }
    public DateTime DataAtualizacao { get; set; }
    public bool RespostaNova { get; set; }
    public string? UltimaMensagem { get; set; }
}

/// <summary>Chamado aberto, com a conversa (app).</summary>
public class ChamadoDetalheDto : ChamadoResumoDto
{
    public string? PrintUrl { get; set; }
    public string? InfoDispositivo { get; set; }
    public List<MensagemSuporteDto> Mensagens { get; set; } = new();
}

/// <summary>Item da lista de chamados no site (admin).</summary>
public class ChamadoAdminResumoDto : ChamadoResumoDto
{
    public int LeitorId { get; set; }
    public string LeitorNome { get; set; } = string.Empty;
    public string LeitorEmail { get; set; } = string.Empty;
    public int TotalMensagens { get; set; }
    public bool UltimaDoSuporte { get; set; }
}

/// <summary>Chamado aberto no site (admin), com dados de quem abriu.</summary>
public class ChamadoAdminDetalheDto : ChamadoAdminResumoDto
{
    public string? PrintUrl { get; set; }
    public string? InfoDispositivo { get; set; }
    public string? LeitorEstado { get; set; }
    public string? LeitorFotoUrl { get; set; }
    public List<MensagemSuporteDto> Mensagens { get; set; } = new();
}

public class ResumoSuporteDto
{
    public int Abertos { get; set; }
    public int Respondidos { get; set; }
    public int Resolvidos { get; set; }
}

// ===== O que a API recebe =====

/// <summary>Formulário "Falar com o suporte" (multipart, por causa do print).</summary>
public class NovoChamadoForm
{
    public string Categoria { get; set; } = string.Empty;
    public string Assunto { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string? InfoDispositivo { get; set; }
    public IFormFile? Print { get; set; }
}

public class NovaMensagemSuporteDto
{
    public string Texto { get; set; } = string.Empty;
}

public class AlterarStatusChamadoDto
{
    public string Status { get; set; } = string.Empty;
}

public static class Suporte
{
    public static readonly string[] Categorias =
        { "Problema técnico", "Conta", "Troca/Match", "Denúncia", "Sugestão", "Outro" };

    public const string Aberto = "Aberto";         // esperando o suporte
    public const string Respondido = "Respondido"; // suporte respondeu, esperando o leitor
    public const string Resolvido = "Resolvido";

    public const int MaxTexto = 2000;
}
