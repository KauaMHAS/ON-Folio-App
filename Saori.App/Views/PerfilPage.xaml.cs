using CommunityToolkit.Mvvm.Input;
using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class PerfilPage : ContentPage
{
    public PerfilPage(PerfilViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        Loaded += async (s, e) => await vm.CarregarCommand.ExecuteAsync(null);

        
    }
}