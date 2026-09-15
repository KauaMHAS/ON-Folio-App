namespace Saori.App.Views;

public partial class BoasVindasPage : ContentPage
{
    public BoasVindasPage() => InitializeComponent();

    private async void OnComecarClicked(object sender, EventArgs e)
        => await Shell.Current.GoToAsync("login");
}