namespace Saori.App.Views;

public partial class BoasVindasPage : ContentPage
{
    public BoasVindasPage()
    {
        InitializeComponent();

    }
    protected override void OnAppearing()
    {
        base.OnAppearing();

        var http = Handler?.MauiContext?.Services.GetService<HttpClient>();
        if (http is not null)
            _ = Task.Run(async () => { try { await http.GetAsync("saude"); } catch { } });
    }
}