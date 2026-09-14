namespace Saori.App.Views;



public partial class TelaInicialPage : ContentPage
{
    public TelaInicialPage() => InitializeComponent();

    private async void OnEntrarClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync("login");
    private async void OnCriarContaClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync("cadastro");
}