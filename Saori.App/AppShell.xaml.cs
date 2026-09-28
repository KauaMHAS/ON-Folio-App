using Saori.App.Views;

namespace Saori.App
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute("cadastro", typeof(CadastroPage));
            Routing.RegisterRoute("login", typeof(LoginPage));
            Routing.RegisterRoute("perfil", typeof(PerfilPage));
            Routing.RegisterRoute("home", typeof(HomePage));
            Routing.RegisterRoute("cadastro-livro", typeof(CadastroLivroPage));
            Routing.RegisterRoute("wishlist", typeof(WishlistPage));
            Routing.RegisterRoute("match", typeof(MatchPage));
            Routing.RegisterRoute("pontos-troca", typeof(PontosTrocaPage));
            Routing.RegisterRoute("trocas", typeof(TrocasPage));
            Routing.RegisterRoute("chat", typeof(ChatPage));
            Routing.RegisterRoute("livros", typeof(LivrosPage));
            Routing.RegisterRoute("perfil-publico", typeof(PerfilPublicoPage));
            Routing.RegisterRoute("boas-vindas", typeof(BoasVindasPage));
            Routing.RegisterRoute("configuracoes", typeof(ConfiguracoesPage));
            Routing.RegisterRoute("alterar-senha", typeof(AlterarSenhaPage));
            Routing.RegisterRoute("preferencias-literarias", typeof(PreferenciasLiterariasPage));
        }
    }
}