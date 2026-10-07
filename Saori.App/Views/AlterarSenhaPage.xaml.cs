using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class AlterarSenhaPage : ContentPage
{
    public AlterarSenhaPage(AlterarSenhaViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}