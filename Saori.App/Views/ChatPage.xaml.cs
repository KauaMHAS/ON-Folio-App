using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class ChatPage : ContentPage
{
    private readonly ChatViewModel _vm;

    public ChatPage(ChatViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _vm.CarregarCommand.ExecuteAsync(null);
        _vm.IniciarAtualizacaoAutomatica();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _vm.PararAtualizacaoAutomatica();
    }

    private async void OnVoltarTapped(object sender, EventArgs e)
        => await Shell.Current.GoToAsync("//app/trocas");
}