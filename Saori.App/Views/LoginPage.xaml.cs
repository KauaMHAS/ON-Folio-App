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

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is LoginViewModel vm)
        {
            PontoLembrar.Opacity =
                vm.LembrarDeMim ? 1 : 0;

            PontoLembrar.Scale =
                vm.LembrarDeMim ? 1 : 0.5;
        }
    }

    private async void AoTocarLembrar(
        object sender,
        TappedEventArgs e)
    {
        if (_animandoLembrar ||
            BindingContext is not LoginViewModel vm)
            return;

        _animandoLembrar = true;

        try
        {
            vm.LembrarDeMim = !vm.LembrarDeMim;

            if (vm.LembrarDeMim)
            {
                await Task.WhenAll(
                    PontoLembrar.ScaleTo(
                        1, 160, Easing.CubicOut),

                    PontoLembrar.FadeTo(1, 160)
                );
            }
            else
            {
                await Task.WhenAll(
                    PontoLembrar.ScaleTo(
                        0.5, 130, Easing.CubicIn),

                    PontoLembrar.FadeTo(0, 130)
                );
            }
        }
        finally
        {
            _animandoLembrar = false;
        }
    }
}