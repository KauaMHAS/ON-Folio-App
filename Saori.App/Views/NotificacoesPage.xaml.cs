using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class NotificacoesPage : ContentPage
{
    private readonly NotificacoesViewModel _vm;

    public NotificacoesPage(NotificacoesViewModel vm)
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