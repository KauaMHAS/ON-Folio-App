using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class DescobrirPage : ContentPage
{
    public DescobrirPage(DescobrirViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        Loaded += async (s, e) => await vm.CarregarCommand.ExecuteAsync(null);
    }
}