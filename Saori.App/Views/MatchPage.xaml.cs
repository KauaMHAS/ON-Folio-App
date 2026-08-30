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
}