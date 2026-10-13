using System;
using System.Collections.Generic;
using System.Text;

namespace Saori.Domain.Entities
{
    public class Leitor
    {
        public int IdLeitor { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty; // hash da senha

        public string? FaixaEtariaPreferida { get; set; }

        public string? BannerUrl { get; set; }

        public DateTime? UltimoAcesso { get; set; }

        public ListaDesejos? ListaDesejos { get; set; }
        public ICollection<Troca> Trocas { get; set; } = new List<Troca>();
        public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
        public ICollection<Notificacao> Notificacoes { get; set; } = new List<Notificacao>();
        public ICollection<Interesse> Interesses { get; set; } = new List<Interesse>();

        
        public ICollection<PreferenciaGenero> PreferenciaGeneros { get; set; } = new List<PreferenciaGenero>();
        public ICollection<PreferenciaAutor> PreferenciaAutores { get; set; } = new List<PreferenciaAutor>();
        public ICollection<PreferenciaIdioma> PreferenciaIdiomas { get; set; } = new List<PreferenciaIdioma>();
        public ICollection<Bloqueio> Bloqueios { get; set; } = new List<Bloqueio>();

        public string? Bio { get; set; }
        public DateTime? DataNascimento { get; set; }
        public string? FotoUrl { get; set; }
        public ICollection<Curtida> Curtidas { get; set; } = new List<Curtida>();

        public bool EhAdmin { get; set; }

        public string? Estado { get; set; }   // UF, ex.: "SP"
    }
}