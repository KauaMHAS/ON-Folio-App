using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class WishlistPage : ContentPage
{
    private readonly WishlistViewModel _vm;

    public WishlistPage(WishlistViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CarregarCommand.ExecuteAsync(null);
    }

    private async void OnVoltarTapped(object sender, TappedEventArgs e)
        => await Shell.Current.GoToAsync("..");
}