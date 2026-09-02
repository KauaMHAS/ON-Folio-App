using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class MatchPage : ContentPage
{
    public MatchPage(MatchViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        Loaded += async (s, e) => await vm.CarregarCommand.ExecuteAsync(null);
    }

    private async void OnConversarClicked(object sender, EventArgs e)
    {
        var match = (sender as Button)?.BindingContext as Saori.App.Models.MatchModels.MatchDto;
        if (match is null) return;
        await Shell.Current.GoToAsync($"chat?idMatch={match.IdMatch}");
    }
}