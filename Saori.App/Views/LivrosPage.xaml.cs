using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class LivrosPage : ContentPage
{
    public LivrosPage(LivrosViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        Loaded += async (s, e) => await vm.CarregarCommand.ExecuteAsync(null);
    }
}