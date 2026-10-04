using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class TrocasPage : ContentPage
{
    private readonly TrocasViewModel _vm;

    public TrocasPage(TrocasViewModel vm)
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