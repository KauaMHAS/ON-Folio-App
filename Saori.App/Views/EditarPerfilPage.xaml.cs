using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class EditarPerfilPage : ContentPage
{
    private readonly EditarPerfilViewModel _vm;

    public EditarPerfilPage(EditarPerfilViewModel vm)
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

    private async void OnVoltarTapped(object sender, EventArgs e) => await Shell.Current.GoToAsync("..");
}