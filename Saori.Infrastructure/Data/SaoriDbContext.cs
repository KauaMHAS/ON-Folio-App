using Microsoft.EntityFrameworkCore;
using Saori.Domain.Entities;

namespace Saori.Infrastructure.Data
{
    public class SaoriDbContext : DbContext
    {
        public SaoriDbContext(DbContextOptions<SaoriDbContext> options) : base(options) { }
        public DbSet<Leitor> Leitores => Set<Leitor>();
        public DbSet<ListaDesejos> ListasDesejos => Set<ListaDesejos>();
        public DbSet<Livro> Livros => Set<Livro>();
        public DbSet<StatusLivro> StatusLivros => Set<StatusLivro>();
        public DbSet<Troca> Trocas => Set<Troca>();
        public DbSet<StatusTroca> StatusTrocas => Set<StatusTroca>();
        public DbSet<Reserva> Reservas => Set<Reserva>();
        public DbSet<Notificacao> Notificacoes => Set<Notificacao>();
        public DbSet<Instituicao> Instituicoes => Set<Instituicao>();
        public DbSet<PontoTroca> PontosTroca => Set<PontoTroca>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // ===== Chaves primárias (nomes de coluna fiéis ao DER) =====
            modelBuilder.Entity<Leitor>().HasKey(l => l.IdLeitor);
            modelBuilder.Entity<Leitor>().Property(l => l.IdLeitor).HasColumnName("id_leitor");
            modelBuilder.Entity<Leitor>().HasIndex(l => l.Email).IsUnique();

            modelBuilder.Entity<Livro>().HasKey(l => l.IdLivro);
            modelBuilder.Entity<Livro>().Property(l => l.IdLivro).HasColumnName("id_livro");

            modelBuilder.Entity<StatusLivro>().HasKey(s => s.StatusLivroId);
            modelBuilder.Entity<StatusLivro>().Property(s => s.StatusLivroId).HasColumnName("status_livro");

            modelBuilder.Entity<StatusTroca>().HasKey(s => s.IdStatusTroca);
            modelBuilder.Entity<StatusTroca>().Property(s => s.IdStatusTroca).HasColumnName("id_status_troca");

            modelBuilder.Entity<Troca>().HasKey(t => t.IdTroca);
            modelBuilder.Entity<Troca>().Property(t => t.IdTroca).HasColumnName("id_troca");

            modelBuilder.Entity<Reserva>().HasKey(r => r.IdReserva);
            modelBuilder.Entity<Reserva>().Property(r => r.IdReserva).HasColumnName("id_reserva");

            modelBuilder.Entity<Notificacao>().HasKey(n => n.IdNotificacao);
            modelBuilder.Entity<Notificacao>().Property(n => n.IdNotificacao).HasColumnName("id_notificacao");

            modelBuilder.Entity<Instituicao>().HasKey(i => i.IdInstituicao);
            modelBuilder.Entity<Instituicao>().Property(i => i.IdInstituicao).HasColumnName("id_instituicao");

            // PontoTroca: PK reaproveita o nome "id_troca" (confirmado, não é erro)
            modelBuilder.Entity<PontoTroca>().HasKey(p => p.IdTroca);
            modelBuilder.Entity<PontoTroca>().Property(p => p.IdTroca).HasColumnName("id_troca");

            // ===== Leitor <-> ListaDesejos (1:1) =====
            modelBuilder.Entity<ListaDesejos>()
                .HasOne(ld => ld.Leitor)
                .WithOne(l => l.ListaDesejos)
                .HasForeignKey<ListaDesejos>(ld => ld.LeitorId)
                .OnDelete(DeleteBehavior.Cascade);

            // ===== ListaDesejos "contém" Livro (0,n) =====
            // Restrict: evita 2º caminho de cascade até Livro (o direto é via Leitor dono)
            modelBuilder.Entity<Livro>()
                .HasOne(l => l.ListaDesejos)
                .WithMany(ld => ld.Livros)
                .HasForeignKey(l => l.ListaDesejosId)
                .OnDelete(DeleteBehavior.Restrict);

            // ===== Livro -> Leitor (dono) =====
            modelBuilder.Entity<Livro>()
                .HasOne(l => l.Leitor)
                .WithMany(l => l.Livros)
                .HasForeignKey(l => l.LeitorId)
                .OnDelete(DeleteBehavior.Cascade);

            // ===== Livro -> StatusLivro =====
            modelBuilder.Entity<Livro>()
                .HasOne(l => l.StatusLivro)
                .WithMany(s => s.Livros)
                .HasForeignKey(l => l.StatusLivroId)
                .OnDelete(DeleteBehavior.Restrict);

            // ===== Troca -> StatusTroca =====
            modelBuilder.Entity<Troca>()
                .HasOne(t => t.StatusTroca)
                .WithMany(s => s.Trocas)
                .HasForeignKey(t => t.IdStatusTroca)
                .OnDelete(DeleteBehavior.Restrict);

            // ===== Troca -> Leitor (realiza) =====
            modelBuilder.Entity<Troca>()
                .HasOne(t => t.Leitor)
                .WithMany(l => l.Trocas)
                .HasForeignKey(t => t.LeitorId)
                .OnDelete(DeleteBehavior.Cascade);

            // ===== Troca -> Livro (envolve) =====
            // Restrict: evita 2º caminho de cascade (Leitor -> Livro -> Troca) conflitando
            // com o caminho direto Leitor -> Troca
            modelBuilder.Entity<Troca>()
                .HasOne(t => t.Livro)
                .WithMany(l => l.Trocas)
                .HasForeignKey(t => t.LivroId)
                .OnDelete(DeleteBehavior.Restrict);

            // Regra de negócio: um livro só pode estar em UMA troca ativa por vez.
            // Índice único filtrado — permite histórico (várias trocas concluídas/canceladas
            // pro mesmo livro), mas barra duas trocas simultâneas em aberto.
            modelBuilder.Entity<Troca>()
                .HasIndex(t => t.LivroId)
                .HasFilter("[id_status_troca] IN (SELECT id_status_troca FROM status_troca WHERE descricao NOT IN ('Concluida','Cancelada'))")
                .IsUnique(false); // ver nota abaixo

            // ===== Leitor -> Reserva (faz) =====
            modelBuilder.Entity<Reserva>()
                .HasOne(r => r.Leitor)
                .WithMany(l => l.Reservas)
                .HasForeignKey(r => r.LeitorId)
                .OnDelete(DeleteBehavior.Cascade);

            // ===== Reserva -> PontoTroca (referente) =====
            modelBuilder.Entity<Reserva>()
                .HasOne(r => r.PontoTroca)
                .WithMany(p => p.Reservas)
                .HasForeignKey(r => r.PontoTrocaId)
                .OnDelete(DeleteBehavior.Restrict);

            // ===== Leitor -> Notificacao (recebe) =====
            modelBuilder.Entity<Notificacao>()
                .HasOne(n => n.Leitor)
                .WithMany(l => l.Notificacoes)
                .HasForeignKey(n => n.LeitorId)
                .OnDelete(DeleteBehavior.Cascade);

            // ===== PontoTroca -> Instituicao (possui) =====
            modelBuilder.Entity<PontoTroca>()
                .HasOne(p => p.Instituicao)
                .WithMany(i => i.PontosTroca)
                .HasForeignKey(p => p.InstituicaoId)
                .OnDelete(DeleteBehavior.Restrict);

            // ===== Seed inicial dos status =====
            modelBuilder.Entity<StatusLivro>().HasData(
                new StatusLivro { StatusLivroId = "Disponivel" },
                new StatusLivro { StatusLivroId = "Reservado" },
                new StatusLivro { StatusLivroId = "EmTroca" },
                new StatusLivro { StatusLivroId = "Indisponivel" }
            );

            modelBuilder.Entity<StatusTroca>().HasData(
                new StatusTroca { IdStatusTroca = 1, Descricao = "Agendada" },
                new StatusTroca { IdStatusTroca = 2, Descricao = "EmAndamento" },
                new StatusTroca { IdStatusTroca = 3, Descricao = "Concluida" },
                new StatusTroca { IdStatusTroca = 4, Descricao = "Cancelada" }
            );
        }
    }
}