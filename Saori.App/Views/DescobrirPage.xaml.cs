using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class DescobrirPage : ContentPage
{
    private readonly DescobrirViewModel _vm;

    public DescobrirPage(DescobrirViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _vm.ReiniciarSelecao();
        await _vm.CarregarCommand.ExecuteAsync(null);
    }
}