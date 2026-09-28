using Saori.App.Models;
using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class PreferenciasLiterariasPage : ContentPage
{
    private readonly PreferenciasLiterariasViewModel _vm;

    public PreferenciasLiterariasPage(PreferenciasLiterariasViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CarregarCommand.ExecuteAsync(null);
    }

    private async void OnGeneroTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is OpcaoSelecionavel opcao)
        {
            opcao.Selecionado = !opcao.Selecionado;
            await _vm.SalvarGenerosEIdiomasCommand.ExecuteAsync(null);
        }
    }

    private async void OnIdiomaTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is OpcaoSelecionavel opcao)
        {
            opcao.Selecionado = !opcao.Selecionado;
            await _vm.SalvarGenerosEIdiomasCommand.ExecuteAsync(null);
        }
    }

    private async void OnAutorTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is string autor)
            await _vm.RemoverAutorCommand.ExecuteAsync(autor);
    }

    private async void OnRemoverBloqueioTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is BloqueioDto bloqueio)
            await _vm.RemoverBloqueioCommand.ExecuteAsync(bloqueio);
    }
}