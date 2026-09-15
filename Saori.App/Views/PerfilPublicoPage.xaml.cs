using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class PerfilPublicoPage : ContentPage
{
    private readonly PerfilPublicoViewModel _vm;

    public PerfilPublicoPage(PerfilPublicoViewModel vm)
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

    private async void OnVoltarTapped(object sender, EventArgs e)
        => await Shell.Current.GoToAsync("..");
}