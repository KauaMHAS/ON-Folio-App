using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities;

public class ContaBiblioteca
{
    public int IdConta { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Senha { get; set; } = string.Empty;       // hash BCrypt
    public string Responsavel { get; set; } = string.Empty;
    public string Status { get; set; } = "Pendente";        // Pendente | Aprovada | Recusada
    public string? MotivoRecusa { get; set; }
    public DateTime DataCriacao { get; set; }
    public int InstituicaoId { get; set; }
    public int PontoTrocaId { get; set; }
}