using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class BloqueadosPage : ContentPage
{
    private readonly BloqueadosViewModel _vm;

    public BloqueadosPage(BloqueadosViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CarregarCommand.ExecuteAsync(null);
    }
}
