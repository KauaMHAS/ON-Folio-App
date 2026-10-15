using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class LoginPage : ContentPage
{
    private bool _animandoLembrar;

    public LoginPage(LoginViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    private async void AoTocarLembrar(
        object sender,
        TappedEventArgs e)
    {
        if (_animandoLembrar ||
            BindingContext is not LoginViewModel vm)
        {
            return;
        }

        _animandoLembrar = true;

        try
        {
            await BordaLembrar.ScaleTo(
                0.85, 70, Easing.CubicOut);

            vm.LembrarDeMim = !vm.LembrarDeMim;

            await BordaLembrar.ScaleTo(
                1, 110, Easing.CubicOut);
        }
        finally
        {
            BordaLembrar.Scale = 1;
            _animandoLembrar = false;
        }
    }
}