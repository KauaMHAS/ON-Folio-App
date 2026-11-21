namespace Saori.Api.DTOs;

public class ResumoAdminDto
{
    public int Leitores { get; set; }
    public int LeitoresAtivos7Dias { get; set; }
    public int Livros { get; set; }
    public int LivrosOfertados { get; set; }
    public int Matches { get; set; }
    public int MatchesConcluidos { get; set; }
    public int EncontrosProximos { get; set; }
    public int EncontrosRealizados { get; set; }
    public int BibliotecasPendentes { get; set; }
    public int BibliotecasAprovadas { get; set; }
    public int BibliotecasRecusadas { get; set; }
    public List<ContagemEstadoDto> LeitoresPorEstado { get; set; } = new();
}

public class ContagemEstadoDto
{
    public string? Estado { get; set; }
    public int Total { get; set; }
}

public class LeitorAdminDto
{
    public int IdLeitor { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Estado { get; set; }
    public string? FotoUrl { get; set; }
    public bool EhAdmin { get; set; }
    public DateTime? UltimoAcesso { get; set; }
    public int TotalLivros { get; set; }
    public int TotalMatches { get; set; }
}

public class LeitorDetalheAdminDto
{
    public int IdLeitor { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Estado { get; set; }
    public string? Bio { get; set; }
    public string? FotoUrl { get; set; }
    public bool EhAdmin { get; set; }
    public DateTime? UltimoAcesso { get; set; }
    public int TotalMatches { get; set; }
    public int MatchesConcluidos { get; set; }
    public List<LivroLeitorAdminDto> Livros { get; set; } = new();
    public List<EncontroLeitorAdminDto> Encontros { get; set; } = new();
}

public class LivroLeitorAdminDto
{
    public int IdLivro { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Autor { get; set; }
    public bool Ofertado { get; set; }
    public string? FotoUrl { get; set; }
    public string? PontoTroca { get; set; }
}

public class EncontroLeitorAdminDto
{
    public int IdEncontro { get; set; }
    public DateTime DataHora { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Local { get; set; } = string.Empty;
    public string? LivroA { get; set; }
    public string? LivroB { get; set; }
}

public class MatchesBibliotecaAdminDto
{
    public int Total { get; set; }
    public int Proximos { get; set; }
    public int Realizados { get; set; }
    public int Concluidos { get; set; }
    public List<MatchBibliotecaAdminDto> Encontros { get; set; } = new();
}

public class MatchBibliotecaAdminDto
{
    public int IdEncontro { get; set; }
    public int IdMatch { get; set; }
    public DateTime DataHora { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool Concluido { get; set; }
    public int LeitorAId { get; set; }
    public string LeitorA { get; set; } = string.Empty;
    public int LeitorBId { get; set; }
    public string LeitorB { get; set; } = string.Empty;
    public string? LivroA { get; set; }
    public string? LivroB { get; set; }
}
