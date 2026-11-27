using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Saori.Domain.Entities;
using Saori.Domain.Entities;
using System.Numerics;

namespace Saori.Infrastructure.Data
{
    public class SaoriDbContext : DbContext
    {
        public SaoriDbContext(DbContextOptions<SaoriDbContext> options) : base(options) { }

        public DbSet<Leitor> Leitores => Set<Leitor>();

        public DbSet<Interesse> Interesses => Set<Interesse>();
        public DbSet<ListaDesejos> ListasDesejos => Set<ListaDesejos>();
        public DbSet<Livro> Livros => Set<Livro>();
        public DbSet<StatusLivro> StatusLivros => Set<StatusLivro>();
        public DbSet<Troca> Trocas => Set<Troca>();
        public DbSet<StatusTroca> StatusTrocas => Set<StatusTroca>();
        public DbSet<Reserva> Reservas => Set<Reserva>();
        public DbSet<Notificacao> Notificacoes => Set<Notificacao>();
        public DbSet<Instituicao> Instituicoes => Set<Instituicao>();
        public DbSet<PontoTroca> PontosTroca => Set<PontoTroca>();

        public DbSet<MensagemChat> MensagensChat => Set<MensagemChat>();

        public DbSet<Match> Matches => Set<Match>();

        public DbSet<FotoLivro> FotosLivro => Set<FotoLivro>();

        public DbSet<Curtida> Curtidas => Set<Curtida>();

        public DbSet<PreferenciaGenero> PreferenciaGeneros => Set<PreferenciaGenero>();
        public DbSet<PreferenciaAutor> PreferenciaAutores => Set<PreferenciaAutor>();
        public DbSet<PreferenciaIdioma> PreferenciaIdiomas => Set<PreferenciaIdioma>();
        public DbSet<Bloqueio> Bloqueios => Set<Bloqueio>();

        public DbSet<Avaliacao> Avaliacoes => Set<Avaliacao>();

        public DbSet<ContaBiblioteca> ContasBiblioteca => Set<ContaBiblioteca>();

        public DbSet<Encontro> Encontros => Set<Encontro>();

        public DbSet<DispositivoPush> DispositivosPush => Set<DispositivoPush>();

        public DbSet<ChamadoSuporte> ChamadosSuporte => Set<ChamadoSuporte>();
        public DbSet<MensagemSuporte> MensagensSuporte => Set<MensagemSuporte>();

        public DbSet<BloqueioUsuario> BloqueiosUsuario => Set<BloqueioUsuario>();
        public DbSet<DenunciaUsuario> DenunciasUsuario => Set<DenunciaUsuario>();



        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // ===== Nomes de tabela (batem com o script SQL, tudo minúsculo) =====
            modelBuilder.Entity<Leitor>().ToTable("leitor");
            modelBuilder.Entity<ListaDesejos>().ToTable("lista_desejos");
            modelBuilder.Entity<Livro>().ToTable("livro");
            modelBuilder.Entity<StatusLivro>().ToTable("status_livro");
            modelBuilder.Entity<Troca>().ToTable("troca");
            modelBuilder.Entity<StatusTroca>().ToTable("status_troca");
            modelBuilder.Entity<Reserva>().ToTable("reserva");
            modelBuilder.Entity<Notificacao>().ToTable("notificacao");
            modelBuilder.Entity<Instituicao>().ToTable("instituicao");
            modelBuilder.Entity<PontoTroca>().ToTable("ponto_troca");

            // ===== Chaves primárias =====
            modelBuilder.Entity<Leitor>().HasKey(l => l.IdLeitor);
            modelBuilder.Entity<Leitor>().Property(l => l.IdLeitor).HasColumnName("id_leitor");
            modelBuilder.Entity<Leitor>().HasIndex(l => l.Email).IsUnique();
            modelBuilder.Entity<Leitor>().Property(l => l.BannerUrl).HasColumnName("banner_url");
            modelBuilder.Entity<Leitor>().Property(l => l.UltimoAcesso).HasColumnName("ultimo_acesso");
            modelBuilder.Entity<Leitor>().Property(l => l.Estado).HasColumnName("estado").HasMaxLength(2).IsFixedLength();


            modelBuilder.Entity<Livro>().HasKey(l => l.IdLivro);
            modelBuilder.Entity<Livro>().Property(l => l.IdLivro).HasColumnName("id_livro");
            modelBuilder.Entity<Livro>().Property(l => l.ListaDesejosId).HasColumnName("id_lista_desejos");
            modelBuilder.Entity<Livro>().Property(l => l.StatusLivroId).HasColumnName("status_livro");
            modelBuilder.Entity<Livro>().Property(l => l.TrocaId).HasColumnName("id_troca");
            modelBuilder.Entity<Livro>().Property(l => l.PontoTrocaId).HasColumnName("id_ponto_troca");
            modelBuilder.Entity<Livro>().Property(l => l.Ofertado).HasColumnName("ofertado");

            modelBuilder.Entity<StatusLivro>().HasKey(s => s.StatusLivroId);
            modelBuilder.Entity<StatusLivro>().Property(s => s.StatusLivroId).HasColumnName("status_livro");

            modelBuilder.Entity<StatusTroca>().HasKey(s => s.IdStatusTroca);
            modelBuilder.Entity<StatusTroca>().Property(s => s.IdStatusTroca).HasColumnName("id_status_troca");

            modelBuilder.Entity<Troca>().HasKey(t => t.IdTroca);
            modelBuilder.Entity<Troca>().Property(t => t.IdTroca).HasColumnName("id_troca");
            modelBuilder.Entity<Troca>().Property(t => t.IdStatusTroca).HasColumnName("id_status_troca");
            modelBuilder.Entity<Troca>().Property(t => t.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<Troca>().Property(t => t.PontosGerados).HasColumnName("pontos_gerados");
            modelBuilder.Entity<Troca>().Property(t => t.DataRetirada).HasColumnName("data_retirada");
            modelBuilder.Entity<Troca>().Property(t => t.DataEntrega).HasColumnName("data_entrega");
            modelBuilder.Entity<Troca>().Property(t => t.LeitorReceptorId).HasColumnName("id_leitor_receptor");
            modelBuilder.Entity<Troca>().Property(t => t.PontoTrocaId).HasColumnName("id_ponto_troca");

            modelBuilder.Entity<Reserva>().HasKey(r => r.IdReserva);
            modelBuilder.Entity<Reserva>().Property(r => r.IdReserva).HasColumnName("id_reserva");
            modelBuilder.Entity<Reserva>().Property(r => r.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<Reserva>().Property(r => r.PontoTrocaId).HasColumnName("id_ponto_troca");

            modelBuilder.Entity<Notificacao>().HasKey(n => n.IdNotificacao);
            modelBuilder.Entity<Notificacao>().Property(n => n.IdNotificacao).HasColumnName("id_notificacao");
            modelBuilder.Entity<Notificacao>().Property(n => n.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<Notificacao>().Property(n => n.DataEnvio).HasColumnName("data_envio");
            modelBuilder.Entity<Notificacao>().Property(n => n.Tipo).HasColumnName("tipo");
            modelBuilder.Entity<Notificacao>().Property(n => n.ReferenciaId).HasColumnName("id_referencia");
            modelBuilder.Entity<Notificacao>().Property(n => n.Quantidade).HasColumnName("quantidade");

            modelBuilder.Entity<Instituicao>().HasKey(i => i.IdInstituicao);
            modelBuilder.Entity<Instituicao>().Property(i => i.IdInstituicao).HasColumnName("id_instituicao");
            modelBuilder.Entity<Instituicao>().Property(i => i.HorarioFuncionamento).HasColumnName("horario_funcionamento");

            // PontoTroca: a PK real da tabela é "id_ponto_troca" (renomeada no script
            // para não colidir com a PK de Troca) — a propriedade C# continua se
            // chamando IdTroca, só o nome da COLUNA no banco é diferente.
            modelBuilder.Entity<PontoTroca>().HasKey(p => p.IdTroca);
            modelBuilder.Entity<PontoTroca>().Property(p => p.IdTroca).HasColumnName("id_ponto_troca");
            modelBuilder.Entity<PontoTroca>().Property(p => p.InstituicaoId).HasColumnName("id_instituicao");
            modelBuilder.Entity<PontoTroca>().Property(p => p.HorarioFuncionamento).HasColumnName("horario_funcionamento");
            modelBuilder.Entity<PontoTroca>().Property(p => p.Descricao).HasColumnName("descricao");
            modelBuilder.Entity<PontoTroca>().Property(p => p.Estado).HasColumnName("estado").HasMaxLength(2).IsFixedLength();


            modelBuilder.Entity<ListaDesejos>().Property(ld => ld.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<ListaDesejos>().Property(ld => ld.DataCriacao).HasColumnName("data_criacao"); // ← adicione essa

            //interesses:


            modelBuilder.Entity<Interesse>().ToTable("interesse");
            modelBuilder.Entity<Interesse>().HasKey(i => i.IdInteresse);
            modelBuilder.Entity<Interesse>().Property(i => i.IdInteresse).HasColumnName("id_interesse");
            modelBuilder.Entity<Interesse>().Property(i => i.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<Interesse>().Property(i => i.DataAdicionado).HasColumnName("data_adicionado");
     

            //MATCHS

            modelBuilder.Entity<Match>().ToTable("match_troca");
            modelBuilder.Entity<Match>().HasKey(m => m.IdMatch);
            modelBuilder.Entity<Match>().Property(m => m.IdMatch).HasColumnName("id_match");
            modelBuilder.Entity<Match>().Property(m => m.DataCriacao).HasColumnName("data_criacao");
            modelBuilder.Entity<Match>().Property(m => m.LeitorAId).HasColumnName("id_leitor_a");
            modelBuilder.Entity<Match>().Property(m => m.LivroAId).HasColumnName("id_livro_a");
            modelBuilder.Entity<Match>().Property(m => m.LeitorBId).HasColumnName("id_leitor_b");
            modelBuilder.Entity<Match>().Property(m => m.LivroBId).HasColumnName("id_livro_b");
            modelBuilder.Entity<Match>().Property(m => m.ConfirmouA).HasColumnName("confirmou_a");
            modelBuilder.Entity<Match>().Property(m => m.ConfirmouB).HasColumnName("confirmou_b");
            modelBuilder.Entity<Match>().Property(m => m.DataConclusao).HasColumnName("data_conclusao");
            modelBuilder.Entity<Match>().Property(m => m.CanceladoPorId).HasColumnName("id_cancelado_por");
            modelBuilder.Entity<Match>().Property(m => m.OcultoA).HasColumnName("oculto_a");
            modelBuilder.Entity<Match>().Property(m => m.OcultoB).HasColumnName("oculto_b");


            //chats

            modelBuilder.Entity<MensagemChat>().ToTable("mensagem_chat");
            modelBuilder.Entity<MensagemChat>().HasKey(m => m.IdMensagem);
            modelBuilder.Entity<MensagemChat>().Property(m => m.IdMensagem).HasColumnName("id_mensagem");
            modelBuilder.Entity<MensagemChat>().Property(m => m.DataEnvio).HasColumnName("data_envio");
            modelBuilder.Entity<MensagemChat>().Property(m => m.MatchId).HasColumnName("id_match");
            modelBuilder.Entity<MensagemChat>().Property(m => m.LeitorRemetenteId).HasColumnName("id_leitor_remetente");

            //fotos 

            modelBuilder.Entity<FotoLivro>().ToTable("foto_livro");
            modelBuilder.Entity<FotoLivro>().HasKey(f => f.IdFoto);
            modelBuilder.Entity<FotoLivro>().Property(f => f.IdFoto).HasColumnName("id_foto");
            modelBuilder.Entity<FotoLivro>().Property(f => f.LivroId).HasColumnName("id_livro");

            //curtida (e relacionado à)

            modelBuilder.Entity<Leitor>().Property(l => l.DataNascimento).HasColumnName("data_nascimento");
            modelBuilder.Entity<Leitor>().Property(l => l.FotoUrl).HasColumnName("foto_url");
            modelBuilder.Entity<Livro>().Property(l => l.Descricao).HasColumnName("descricao");

            modelBuilder.Entity<Curtida>().ToTable("curtida");
            modelBuilder.Entity<Curtida>().HasKey(c => c.IdCurtida);
            modelBuilder.Entity<Curtida>().Property(c => c.IdCurtida).HasColumnName("id_curtida");
            modelBuilder.Entity<Curtida>().Property(c => c.DataAcao).HasColumnName("data_acao");
            modelBuilder.Entity<Curtida>().Property(c => c.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<Curtida>().Property(c => c.LivroId).HasColumnName("id_livro");
            modelBuilder.Entity<Curtida>().Property(c => c.LivroOferecidoId).HasColumnName("id_livro_oferecido");
            modelBuilder.Entity<Curtida>().HasOne<Livro>().WithMany()
                .HasForeignKey(c => c.LivroOferecidoId).OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Curtida>().HasOne(c => c.Leitor).WithMany(l => l.Curtidas)
                .HasForeignKey(c => c.LeitorId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Curtida>().HasOne(c => c.Livro).WithMany()
                .HasForeignKey(c => c.LivroId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Curtida>().HasIndex(c => new { c.LeitorId, c.LivroId }).IsUnique();

            //avaliação

            modelBuilder.Entity<Avaliacao>().ToTable("avaliacao");
            modelBuilder.Entity<Avaliacao>().HasKey(a => a.IdAvaliacao);
            modelBuilder.Entity<Avaliacao>().Property(a => a.IdAvaliacao).HasColumnName("id_avaliacao");
            modelBuilder.Entity<Avaliacao>().Property(a => a.MatchId).HasColumnName("id_match");
            modelBuilder.Entity<Avaliacao>().Property(a => a.AvaliadorId).HasColumnName("id_avaliador");
            modelBuilder.Entity<Avaliacao>().Property(a => a.AvaliadoId).HasColumnName("id_avaliado");
            modelBuilder.Entity<Avaliacao>().Property(a => a.DataCriacao).HasColumnName("data_criacao");
            modelBuilder.Entity<Avaliacao>().HasOne<Match>().WithMany()
    .HasForeignKey(a => a.MatchId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Avaliacao>().HasOne<Leitor>().WithMany()
                .HasForeignKey(a => a.AvaliadorId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Avaliacao>().HasOne<Leitor>().WithMany()
                .HasForeignKey(a => a.AvaliadoId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Avaliacao>().HasIndex(a => new { a.MatchId, a.AvaliadorId }).IsUnique();


            //configurações 
            modelBuilder.Entity<Leitor>().Property(l => l.FaixaEtariaPreferida).HasColumnName("faixa_etaria_preferida");
            modelBuilder.Entity<Livro>().Property(l => l.Idioma).HasColumnName("idioma");
            modelBuilder.Entity<Livro>().Property(l => l.FaixaEtaria).HasColumnName("faixa_etaria");

            modelBuilder.Entity<PreferenciaGenero>().ToTable("preferencia_genero");
            modelBuilder.Entity<PreferenciaGenero>().HasKey(p => p.IdPreferenciaGenero);
            modelBuilder.Entity<PreferenciaGenero>().Property(p => p.IdPreferenciaGenero).HasColumnName("id_preferencia_genero");
            modelBuilder.Entity<PreferenciaGenero>().Property(p => p.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<PreferenciaGenero>().HasOne(p => p.Leitor).WithMany(l => l.PreferenciaGeneros)
                .HasForeignKey(p => p.LeitorId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PreferenciaAutor>().ToTable("preferencia_autor");
            modelBuilder.Entity<PreferenciaAutor>().HasKey(p => p.IdPreferenciaAutor);
            modelBuilder.Entity<PreferenciaAutor>().Property(p => p.IdPreferenciaAutor).HasColumnName("id_preferencia_autor");
            modelBuilder.Entity<PreferenciaAutor>().Property(p => p.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<PreferenciaAutor>().HasOne(p => p.Leitor).WithMany(l => l.PreferenciaAutores)
                .HasForeignKey(p => p.LeitorId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PreferenciaIdioma>().ToTable("preferencia_idioma");
            modelBuilder.Entity<PreferenciaIdioma>().HasKey(p => p.IdPreferenciaIdioma);
            modelBuilder.Entity<PreferenciaIdioma>().Property(p => p.IdPreferenciaIdioma).HasColumnName("id_preferencia_idioma");
            modelBuilder.Entity<PreferenciaIdioma>().Property(p => p.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<PreferenciaIdioma>().HasOne(p => p.Leitor).WithMany(l => l.PreferenciaIdiomas)
                .HasForeignKey(p => p.LeitorId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Bloqueio>().ToTable("bloqueio");
            modelBuilder.Entity<Bloqueio>().HasKey(b => b.IdBloqueio);
            modelBuilder.Entity<Bloqueio>().Property(b => b.IdBloqueio).HasColumnName("id_bloqueio");
            modelBuilder.Entity<Bloqueio>().Property(b => b.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<Bloqueio>().HasOne(b => b.Leitor).WithMany(l => l.Bloqueios)
                .HasForeignKey(b => b.LeitorId).OnDelete(DeleteBehavior.Cascade);


            modelBuilder.Entity<Leitor>().Property(l => l.EhAdmin).HasColumnName("eh_admin");

            modelBuilder.Entity<PontoTroca>().Property(p => p.Ativo).HasColumnName("ativo");
            modelBuilder.Entity<PontoTroca>().Property(p => p.Origem).HasColumnName("origem");
            modelBuilder.Entity<PontoTroca>().Property(p => p.FotoUrl).HasColumnName("foto_url");
            modelBuilder.Entity<PontoTroca>().Property(p => p.Telefone).HasColumnName("telefone");

            modelBuilder.Entity<ContaBiblioteca>().ToTable("conta_biblioteca");
            modelBuilder.Entity<ContaBiblioteca>().HasKey(c => c.IdConta);
            modelBuilder.Entity<ContaBiblioteca>().Property(c => c.IdConta).HasColumnName("id_conta");
            modelBuilder.Entity<ContaBiblioteca>().Property(c => c.MotivoRecusa).HasColumnName("motivo_recusa");
            modelBuilder.Entity<ContaBiblioteca>().Property(c => c.DataCriacao).HasColumnName("data_criacao");
            modelBuilder.Entity<ContaBiblioteca>().Property(c => c.InstituicaoId).HasColumnName("id_instituicao");
            modelBuilder.Entity<ContaBiblioteca>().Property(c => c.PontoTrocaId).HasColumnName("id_ponto_troca");
            modelBuilder.Entity<ContaBiblioteca>().HasIndex(c => c.Email).IsUnique();
            modelBuilder.Entity<ContaBiblioteca>().HasOne<Instituicao>().WithMany()
                .HasForeignKey(c => c.InstituicaoId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<ContaBiblioteca>().HasOne<PontoTroca>().WithMany()
                .HasForeignKey(c => c.PontoTrocaId).OnDelete(DeleteBehavior.Cascade);

            //Encontros

            modelBuilder.Entity<Encontro>().ToTable("encontro");
            modelBuilder.Entity<Encontro>().HasKey(e => e.IdEncontro);
            modelBuilder.Entity<Encontro>().Property(e => e.IdEncontro).HasColumnName("id_encontro");
            modelBuilder.Entity<Encontro>().Property(e => e.MatchId).HasColumnName("id_match");
            modelBuilder.Entity<Encontro>().Property(e => e.PontoTrocaId).HasColumnName("id_ponto_troca");
            modelBuilder.Entity<Encontro>().Property(e => e.DataHora).HasColumnName("data_hora");
            modelBuilder.Entity<Encontro>().Property(e => e.PropostoPorId).HasColumnName("id_proposto_por");
            modelBuilder.Entity<Encontro>().Property(e => e.Status).HasColumnName("status");
            modelBuilder.Entity<Encontro>().Property(e => e.DataCriacao).HasColumnName("data_criacao");
            modelBuilder.Entity<Encontro>().Property(e => e.DataResposta).HasColumnName("data_resposta");

            modelBuilder.Entity<Encontro>().HasOne(e => e.Match).WithMany()
                .HasForeignKey(e => e.MatchId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Encontro>().HasOne(e => e.PontoTroca).WithMany()
                .HasForeignKey(e => e.PontoTrocaId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Encontro>().HasOne(e => e.PropostoPor).WithMany()
                .HasForeignKey(e => e.PropostoPorId).OnDelete(DeleteBehavior.Restrict);





            // Push (celulares que recebem notificação)
            modelBuilder.Entity<DispositivoPush>().ToTable("dispositivo_push");
            modelBuilder.Entity<DispositivoPush>().HasKey(d => d.IdDispositivo);
            modelBuilder.Entity<DispositivoPush>().Property(d => d.IdDispositivo).HasColumnName("id_dispositivo");
            modelBuilder.Entity<DispositivoPush>().Property(d => d.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<DispositivoPush>().Property(d => d.Token).HasColumnName("token").HasMaxLength(512);
            modelBuilder.Entity<DispositivoPush>().Property(d => d.Plataforma).HasColumnName("plataforma").HasMaxLength(20);
            modelBuilder.Entity<DispositivoPush>().Property(d => d.DataAtualizacao).HasColumnName("data_atualizacao");
            modelBuilder.Entity<DispositivoPush>().HasIndex(d => d.Token).IsUnique();
            modelBuilder.Entity<DispositivoPush>().HasOne<Leitor>().WithMany()
                .HasForeignKey(d => d.LeitorId).OnDelete(DeleteBehavior.Cascade);

            // Suporte técnico (chamados e conversa)
            modelBuilder.Entity<ChamadoSuporte>().ToTable("chamado_suporte");
            modelBuilder.Entity<ChamadoSuporte>().HasKey(c => c.IdChamado);
            modelBuilder.Entity<ChamadoSuporte>().Property(c => c.IdChamado).HasColumnName("id_chamado");
            modelBuilder.Entity<ChamadoSuporte>().Property(c => c.LeitorId).HasColumnName("id_leitor");
            modelBuilder.Entity<ChamadoSuporte>().Property(c => c.Categoria).HasColumnName("categoria").HasMaxLength(30);
            modelBuilder.Entity<ChamadoSuporte>().Property(c => c.Assunto).HasColumnName("assunto").HasMaxLength(80);
            modelBuilder.Entity<ChamadoSuporte>().Property(c => c.Status).HasColumnName("status").HasMaxLength(20);
            modelBuilder.Entity<ChamadoSuporte>().Property(c => c.PrintUrl).HasColumnName("print_url");
            modelBuilder.Entity<ChamadoSuporte>().Property(c => c.InfoDispositivo).HasColumnName("info_dispositivo").HasMaxLength(200);
            modelBuilder.Entity<ChamadoSuporte>().Property(c => c.LidoPeloLeitor).HasColumnName("lido_pelo_leitor");
            modelBuilder.Entity<ChamadoSuporte>().Property(c => c.DataCriacao).HasColumnName("data_criacao");
            modelBuilder.Entity<ChamadoSuporte>().Property(c => c.DataAtualizacao).HasColumnName("data_atualizacao");
            modelBuilder.Entity<ChamadoSuporte>().HasOne(c => c.Leitor).WithMany()
                .HasForeignKey(c => c.LeitorId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MensagemSuporte>().ToTable("mensagem_suporte");
            modelBuilder.Entity<MensagemSuporte>().HasKey(m => m.IdMensagem);
            modelBuilder.Entity<MensagemSuporte>().Property(m => m.IdMensagem).HasColumnName("id_mensagem");
            modelBuilder.Entity<MensagemSuporte>().Property(m => m.ChamadoId).HasColumnName("id_chamado");
            modelBuilder.Entity<MensagemSuporte>().Property(m => m.Texto).HasColumnName("texto");
            modelBuilder.Entity<MensagemSuporte>().Property(m => m.DoSuporte).HasColumnName("do_suporte");
            modelBuilder.Entity<MensagemSuporte>().Property(m => m.AutorId).HasColumnName("id_autor");
            modelBuilder.Entity<MensagemSuporte>().Property(m => m.DataEnvio).HasColumnName("data_envio");
            modelBuilder.Entity<MensagemSuporte>().HasOne(m => m.Chamado).WithMany(c => c.Mensagens)
                .HasForeignKey(m => m.ChamadoId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<MensagemSuporte>().HasOne<Leitor>().WithMany()
                .HasForeignKey(m => m.AutorId).OnDelete(DeleteBehavior.SetNull);

            // Usuários bloqueados
            modelBuilder.Entity<BloqueioUsuario>().ToTable("bloqueio_usuario");
            modelBuilder.Entity<BloqueioUsuario>().HasKey(b => b.IdBloqueioUsuario);
            modelBuilder.Entity<BloqueioUsuario>().Property(b => b.IdBloqueioUsuario).HasColumnName("id_bloqueio_usuario");
            modelBuilder.Entity<BloqueioUsuario>().Property(b => b.BloqueadorId).HasColumnName("id_bloqueador");
            modelBuilder.Entity<BloqueioUsuario>().Property(b => b.BloqueadoId).HasColumnName("id_bloqueado");
            modelBuilder.Entity<BloqueioUsuario>().Property(b => b.DataCriacao).HasColumnName("data_criacao");
            modelBuilder.Entity<BloqueioUsuario>().HasIndex(b => new { b.BloqueadorId, b.BloqueadoId }).IsUnique();
            modelBuilder.Entity<BloqueioUsuario>().HasOne<Leitor>().WithMany()
                .HasForeignKey(b => b.BloqueadorId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<BloqueioUsuario>().HasOne<Leitor>().WithMany()
                .HasForeignKey(b => b.BloqueadoId).OnDelete(DeleteBehavior.Cascade);

            // Denúncias (uma por par denunciante/denunciado)
            modelBuilder.Entity<DenunciaUsuario>().ToTable("denuncia_usuario");
            modelBuilder.Entity<DenunciaUsuario>().HasKey(d => d.IdDenunciaUsuario);
            modelBuilder.Entity<DenunciaUsuario>().Property(d => d.IdDenunciaUsuario).HasColumnName("id_denuncia_usuario");
            modelBuilder.Entity<DenunciaUsuario>().Property(d => d.DenuncianteId).HasColumnName("id_denunciante");
            modelBuilder.Entity<DenunciaUsuario>().Property(d => d.DenunciadoId).HasColumnName("id_denunciado");
            modelBuilder.Entity<DenunciaUsuario>().Property(d => d.ChamadoId).HasColumnName("id_chamado");
            modelBuilder.Entity<DenunciaUsuario>().Property(d => d.DataCriacao).HasColumnName("data_criacao");
            modelBuilder.Entity<DenunciaUsuario>().HasIndex(d => new { d.DenuncianteId, d.DenunciadoId }).IsUnique();
            modelBuilder.Entity<DenunciaUsuario>().HasOne<Leitor>().WithMany()
                .HasForeignKey(d => d.DenuncianteId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<DenunciaUsuario>().HasOne<Leitor>().WithMany()
                .HasForeignKey(d => d.DenunciadoId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<DenunciaUsuario>().HasOne<ChamadoSuporte>().WithMany()
                .HasForeignKey(d => d.ChamadoId).OnDelete(DeleteBehavior.SetNull);

            // ===== Leitor <-> ListaDesejos (1:1) =====
            modelBuilder.Entity<ListaDesejos>()
                .HasOne(ld => ld.Leitor)
                .WithOne(l => l.ListaDesejos)
                .HasForeignKey<ListaDesejos>(ld => ld.LeitorId)
                .OnDelete(DeleteBehavior.Cascade);

            // ===== ListaDesejos "contém" Livro (0,n) =====
            modelBuilder.Entity<Livro>()
                .HasOne(l => l.ListaDesejos)
                .WithMany(ld => ld.Livros)
                .HasForeignKey(l => l.ListaDesejosId)
                .OnDelete(DeleteBehavior.Restrict);

            // ===== Livro -> StatusLivro =====
            modelBuilder.Entity<Livro>()
                .HasOne(l => l.StatusLivro)
                .WithMany(s => s.Livros)
                .HasForeignKey(l => l.StatusLivroId)
                .OnDelete(DeleteBehavior.Restrict);

            // ===== Livro -> Troca (envolve, 0..1) =====
            // Se a Troca for apagada, o Livro só perde a associação (não é apagado junto)
            modelBuilder.Entity<Livro>()
                .HasOne(l => l.Troca)
                .WithMany(t => t.Livros)
                .HasForeignKey(l => l.TrocaId)
                .OnDelete(DeleteBehavior.SetNull);

            // ===== Troca -> StatusTroca =====
            modelBuilder.Entity<Troca>()
                .HasOne(t => t.StatusTroca)
                .WithMany(s => s.Trocas)
                .HasForeignKey(t => t.IdStatusTroca)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Troca>()
                .HasOne(t => t.LeitorReceptor).WithMany()
                .HasForeignKey(t => t.LeitorReceptorId)
                .OnDelete(DeleteBehavior.Restrict); // Restrict: Troca já tem outra FK pra Leitor (LeitorId)

            modelBuilder.Entity<Troca>()
                .HasOne(t => t.PontoTroca).WithMany()
                .HasForeignKey(t => t.PontoTrocaId)
                .OnDelete(DeleteBehavior.SetNull);

            // ===== Troca -> Leitor (realiza) =====
            modelBuilder.Entity<Troca>()
                .HasOne(t => t.Leitor)
                .WithMany(l => l.Trocas)
                .HasForeignKey(t => t.LeitorId)
                .OnDelete(DeleteBehavior.Cascade);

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

            // ===== Interesse -> Leitor (possui) =====
            modelBuilder.Entity<Interesse>()
                .HasOne(i => i.Leitor)
                .WithMany(l => l.Interesses)
                .HasForeignKey(i => i.LeitorId)
                .OnDelete(DeleteBehavior.Cascade);
            // ===== Livro -> PontoDeTroca (possui) =====
            modelBuilder.Entity<Livro>()
                .HasOne(l => l.PontoTroca)
                .WithMany(p => p.LivrosArmazenados)
                .HasForeignKey(l => l.PontoTrocaId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<FotoLivro>()
                .HasOne(f => f.Livro)
                .WithMany(l => l.Fotos)
                .HasForeignKey(f => f.LivroId)
                .OnDelete(DeleteBehavior.Cascade);


            modelBuilder.Entity<MensagemChat>()
                .HasOne(m => m.Match).WithMany()
                .HasForeignKey(m => m.MatchId).OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MensagemChat>()
                .HasOne(m => m.LeitorRemetente).WithMany()
                .HasForeignKey(m => m.LeitorRemetenteId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Match>().HasOne(m => m.LeitorA).WithMany()
    .HasForeignKey(m => m.LeitorAId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Match>().HasOne(m => m.LeitorB).WithMany()
                .HasForeignKey(m => m.LeitorBId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Match>().HasOne(m => m.LivroA).WithMany()
                .HasForeignKey(m => m.LivroAId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Match>().HasOne(m => m.LivroB).WithMany()
                .HasForeignKey(m => m.LivroBId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Match>().HasIndex(m => new { m.LivroAId, m.LivroBId }).IsUnique();

            // Regra de negócio: um livro só pode estar em UMA troca ativa por vez
            // (esse índice não é criado automaticamente pelo EF sem migrations —
            // se quiser essa regra valendo, crie o índice direto no SQL também)
        }
    }
}