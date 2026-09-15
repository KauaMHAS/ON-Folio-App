using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class Leitor
    {
        public int IdLeitor { get; set; }
        public string Nome { get; set; } = string.Empty;
        public int Pontos { get; set; } = 0;
        public string Email { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty; // hash da senha

        public ListaDesejos? ListaDesejos { get; set; }
        public ICollection<Troca> Trocas { get; set; } = new List<Troca>();
        public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
        public ICollection<Notificacao> Notificacoes { get; set; } = new List<Notificacao>();
        public ICollection<Interesse> Interesses { get; set; } = new List<Interesse>();

        public string? Bio { get; set; }
        public DateTime? DataNascimento { get; set; }
        public string? FotoUrl { get; set; }
        public ICollection<Curtida> Curtidas { get; set; } = new List<Curtida>();
    }
}