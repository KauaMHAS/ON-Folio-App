namespace Saori.Domain.Entities
{
    public class Match
    {
        public int IdMatch { get; set; }
        public string Status { get; set; } = "Pendente";
        public DateTime DataCriacao { get; set; } = DateTime.UtcNow;

        public int LeitorAId { get; set; }
        public Leitor LeitorA { get; set; } = null!;

        public int LivroAId { get; set; } // livro do LeitorA que o LeitorB quer
        public Livro LivroA { get; set; } = null!;

        public int LeitorBId { get; set; }
        public Leitor LeitorB { get; set; } = null!;

        public int LivroBId { get; set; } // livro do LeitorB que o LeitorA quer
        public Livro LivroB { get; set; } = null!;

        public bool ConfirmouA { get; set; }
        public bool ConfirmouB { get; set; }
        public DateTime? DataConclusao { get; set; }

        // Quem cancelou o match (null = não foi cancelado por uma pessoa)
        public int? CanceladoPorId { get; set; }

        // Conversa apagada da lista de cada um (a outra pessoa continua vendo a dela)
        public bool OcultoA { get; set; }
        public bool OcultoB { get; set; }
    }
}
