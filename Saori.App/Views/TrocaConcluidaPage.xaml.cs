using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class TrocaConcluidaPage : ContentPage
{
    public TrocaConcluidaPage(TrocaConcluidaViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}