using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class CadastroPage : ContentPage
{
    public CadastroPage(CadastroViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}