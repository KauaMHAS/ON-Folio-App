using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class CadastroLivroPage : ContentPage
{
    public CadastroLivroPage(CadastroLivroViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}