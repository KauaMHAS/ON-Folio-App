using Saori.App.Views;

namespace Saori.App
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute("cadastro", typeof(CadastroPage));
            Routing.RegisterRoute("perfil", typeof(PerfilPage));
            Routing.RegisterRoute("home", typeof(MainPage));
            Routing.RegisterRoute("cadastro-livro", typeof(CadastroLivroPage));
        }
    }
}