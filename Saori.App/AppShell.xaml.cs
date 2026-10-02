using Saori.App.Views;


namespace Saori.App
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute("boasvindas", typeof(BoasVindasPage));
            Routing.RegisterRoute("match", typeof(MatchPage));
            Routing.RegisterRoute("login", typeof(LoginPage));
            Routing.RegisterRoute("cadastro", typeof(CadastroPage));
            Routing.RegisterRoute("cadastro-livro", typeof(CadastroLivroPage));
            Routing.RegisterRoute("wishlist", typeof(WishlistPage));
            Routing.RegisterRoute("pontos-troca", typeof(PontosTrocaPage));
            Routing.RegisterRoute("chat", typeof(ChatPage));
            Routing.RegisterRoute("home", typeof(HomePage));
            Routing.RegisterRoute("perfil-publico", typeof(PerfilPublicoPage));
            Routing.RegisterRoute("configuracoes", typeof(ConfiguracoesPage));
            Routing.RegisterRoute("editar-perfil", typeof(EditarPerfilPage));
            Routing.RegisterRoute("alterar-senha", typeof(AlterarSenhaPage));
            Routing.RegisterRoute("preferencias-literarias", typeof(PreferenciasLiterariasPage));
        }
    }
}