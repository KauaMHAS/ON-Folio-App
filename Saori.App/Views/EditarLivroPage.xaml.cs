using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class EditarLivroPage : ContentPage
{
    public EditarLivroPage(EditarLivroViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}