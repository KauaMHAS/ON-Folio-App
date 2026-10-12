using Saori.App.ViewModels;

namespace Saori.App.Views;

public partial class ProporEncontroPage : ContentPage
{
    private readonly ProporEncontroViewModel _vm;

    public ProporEncontroPage(ProporEncontroViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;

        // Datas feitas aqui (e não por binding) porque o tipo do DatePicker.Date
        // mudou entre versões do MAUI (DateTime / DateTime?)
        var amanha = DateTime.Today.AddDays(1);
        DataPicker.MinimumDate = DateTime.Today;
        DataPicker.MaximumDate = DateTime.Today.AddDays(90);
        DataPicker.Date = amanha;
        _vm.Data = amanha;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CarregarCommand.ExecuteAsync(null);
    }

    private void OnDataSelecionada(object? sender, DateChangedEventArgs e)
    {
        if (e.NewDate is DateTime nova) _vm.Data = nova;
    }
}