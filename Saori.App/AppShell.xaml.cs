using Saori.App.Views;

namespace Saori.App
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // "match" é a lista de matches confirmados (aberta pelo ícone 💬).
            // A aba Match da barra inferior usa a rota "descobrir".
            Routing.RegisterRoute("boas-vindas", typeof(BoasVindasPage));
            Routing.RegisterRoute("login", typeof(LoginPage));
            Routing.RegisterRoute("match", typeof(MatchPage));
            Routing.RegisterRoute("cadastro", typeof(CadastroPage));
            Routing.RegisterRoute("cadastro-livro", typeof(CadastroLivroPage));
            Routing.RegisterRoute("troca-concluida", typeof(TrocaConcluidaPage));
            Routing.RegisterRoute("wishlist", typeof(WishlistPage));
            Routing.RegisterRoute("pontos-troca", typeof(PontosTrocaPage));
            Routing.RegisterRoute("chat", typeof(ChatPage));
            Routing.RegisterRoute("perfil-publico", typeof(PerfilPublicoPage));
            Routing.RegisterRoute("configuracoes", typeof(ConfiguracoesPage));
            Routing.RegisterRoute("editar-perfil", typeof(EditarPerfilPage));
            Routing.RegisterRoute("alterar-senha", typeof(AlterarSenhaPage));
            Routing.RegisterRoute("alterar-email", typeof(AlterarEmailPage));
            Routing.RegisterRoute("preferencias-literarias", typeof(PreferenciasLiterariasPage));
            Routing.RegisterRoute("editar-livro", typeof(EditarLivroPage));
            Routing.RegisterRoute("propor-encontro", typeof(ProporEncontroPage));
            Routing.RegisterRoute("notificacoes", typeof(NotificacoesPage));

            // Suporte técnico
            Routing.RegisterRoute("ajuda", typeof(AjudaPage));
            Routing.RegisterRoute("novo-chamado", typeof(NovoChamadoPage));
            Routing.RegisterRoute("meus-chamados", typeof(MeusChamadosPage));
            Routing.RegisterRoute("chamado", typeof(ChamadoPage));

            // Bloquear / denunciar
            Routing.RegisterRoute("denunciar", typeof(DenunciarPage));
            Routing.RegisterRoute("usuarios-bloqueados", typeof(BloqueadosPage));
        }
    }
}
