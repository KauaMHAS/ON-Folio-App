using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class TrocasPage : ContentPage
{
    public TrocasPage(TrocasViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        Loaded += async (s, e) => await vm.CarregarCommand.ExecuteAsync(null);
    }
}