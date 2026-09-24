namespace Saori.App.Views;

public partial class BoasVindasPage : ContentPage
{
    public BoasVindasPage()
    {
        InitializeComponent();
        Opacity = 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await this.FadeTo(1, 420, Easing.CubicOut);
    }

    private async void OnComecarTapped(object sender, EventArgs e)
    {
        // Feedback visual discreto ao pressionar
        await BotaoComecar.ScaleTo(0.96, 80, Easing.CubicOut);
        await BotaoComecar.ScaleTo(1.0, 80, Easing.CubicIn);

        await Shell.Current.GoToAsync("login");
    }
}