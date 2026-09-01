using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class PontosTrocaPage : ContentPage
{
    public PontosTrocaPage(PontosTrocaViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        Loaded += async (s, e) => await vm.CarregarCommand.ExecuteAsync(null);
    }
}