using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class AlterarEmailPage : ContentPage
{
    private readonly AlterarEmailViewModel _vm;

    public AlterarEmailPage(AlterarEmailViewModel vm)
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
