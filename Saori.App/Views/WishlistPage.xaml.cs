using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class WishlistPage : ContentPage
{
    public WishlistPage(WishlistViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        Loaded += async (s, e) => await vm.CarregarCommand.ExecuteAsync(null);
    }
}