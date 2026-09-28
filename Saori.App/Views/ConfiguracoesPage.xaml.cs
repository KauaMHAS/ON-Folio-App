
using Saori.App.ViewModels;
namespace Saori.App.Views;

public partial class ConfiguracoesPage : ContentPage
{
    public ConfiguracoesPage(ConfiguracoesViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    private async void OnVoltarTapped(object sender, EventArgs e) => await Shell.Current.GoToAsync("..");
}