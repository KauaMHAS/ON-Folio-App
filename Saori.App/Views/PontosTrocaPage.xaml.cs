using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class PontosTrocaPage : ContentPage
{
    private readonly PontosTrocaViewModel _vm;

    public PontosTrocaPage(PontosTrocaViewModel vm)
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
}