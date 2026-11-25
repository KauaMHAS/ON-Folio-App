using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class ChatPage : ContentPage
{
    private readonly ChatViewModel _vm;

    // true enquanto a pessoa está vendo o fim da conversa
    private bool _pertoDoFim = true;

    public ChatPage(ChatViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        _vm = vm;

        _vm.MensagensChegaram += OnMensagensChegaram;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _vm.CarregarCommand.ExecuteAsync(null);
        _vm.IniciarAtualizacaoAutomatica();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _vm.PararAtualizacaoAutomatica();
    }

    // Desce até a última mensagem quando chega coisa nova.
    // Se a pessoa subiu para ler mensagens antigas, só desce quando for mensagem dela (forcar).
    private void OnMensagensChegaram(bool forcar, bool animar)
    {
        if (!forcar && !_pertoDoFim) return;
        RolarParaFim(animar);
    }

    private void RolarParaFim(bool animar)
    {
        Dispatcher.Dispatch(async () =>
        {
            // espera a lista desenhar o item novo antes de rolar
            await Task.Delay(80);

            var total = _vm.Mensagens.Count;
            if (total == 0) return;

            ListaMensagens.ScrollTo(total - 1, position: ScrollToPosition.End, animate: animar);
            _pertoDoFim = true;
        });
    }

    private void OnMensagensScrolled(object? sender, ItemsViewScrolledEventArgs e)
        => _pertoDoFim = e.LastVisibleItemIndex >= _vm.Mensagens.Count - 2;

    // Ao abrir o teclado, as últimas mensagens não ficam escondidas
    private void OnCampoFocused(object? sender, FocusEventArgs e) => RolarParaFim(animar: true);

    private async void OnVoltarTapped(object sender, EventArgs e)
        => await Shell.Current.GoToAsync("//app/trocas");
}
