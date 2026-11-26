using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class NovoChamadoPage : ContentPage
{
    public NovoChamadoPage(NovoChamadoViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
