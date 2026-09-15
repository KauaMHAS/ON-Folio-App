using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class MatchPage : ContentPage
{
    private readonly MatchViewModel _vm;

    public MatchPage(MatchViewModel vm)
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