using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class AjudaPage : ContentPage
{
    private readonly AjudaViewModel _vm;

    public AjudaPage(AjudaViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    // Recarrega ao voltar (por exemplo, depois de ver a resposta de um chamado)
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CarregarCommand.ExecuteAsync(null);
    }
}
