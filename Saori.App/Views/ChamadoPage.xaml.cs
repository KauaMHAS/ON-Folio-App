using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class ChamadoPage : ContentPage
{
    private readonly ChamadoViewModel _vm;

    public ChamadoPage(ChamadoViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
        _vm.MensagensMudaram += RolarParaFim;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CarregarCommand.ExecuteAsync(null);
        _vm.IniciarAtualizacao();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _vm.PararAtualizacao();
    }

    private void RolarParaFim()
    {
        Dispatcher.Dispatch(async () =>
        {
            await Task.Delay(80); // espera a lista desenhar a mensagem nova
            var total = _vm.Mensagens.Count;
            if (total > 0)
                ListaMensagens.ScrollTo(total - 1, position: ScrollToPosition.End, animate: true);
        });
    }

    private void OnCampoFocused(object? sender, FocusEventArgs e) => RolarParaFim();
}
