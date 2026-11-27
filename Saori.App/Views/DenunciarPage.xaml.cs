using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class DenunciarPage : ContentPage
{
    public DenunciarPage(DenunciarViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
