using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class MeusChamadosPage : ContentPage
{
    private readonly MeusChamadosViewModel _vm;

    public MeusChamadosPage(MeusChamadosViewModel vm)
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
