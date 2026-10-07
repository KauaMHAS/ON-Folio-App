using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _vm;

    public HomePage(HomeViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CarregarCommand.ExecuteAsync(null);
        await _vm.AtualizarNotificacoesAsync();
        _vm.IniciarAtualizacaoNotificacoes();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _vm.PararAtualizacaoNotificacoes();
    }
}