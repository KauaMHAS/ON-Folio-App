using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

[QueryProperty(nameof(IdMatch), "idMatch")]
public partial class ProporEncontroViewModel : ObservableObject
{
    private readonly EncontroService _encontroService;

    public ProporEncontroViewModel(EncontroService encontroService)
    {
        _encontroService = encontroService;

        // De 30 em 30 minutos, das 07:00 às 21:00
        for (var h = 7; h <= 20; h++)
        {
            Horarios.Add($"{h:00}:00");
            Horarios.Add($"{h:00}:30");
        }
        Horarios.Add("21:00");
    }

    public ObservableCollection<PontoParceiroDto> Pontos { get; } = new();
    public List<string> Horarios { get; } = new();

    [ObservableProperty] private int idMatch;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DicaHorario))]
    private PontoParceiroDto? pontoSelecionado;

    [ObservableProperty] private DateTime? data = DateTime.Today.AddDays(1);
    [ObservableProperty] private string? horaSelecionada = "14:00";
    [ObservableProperty] private bool carregando;
    [ObservableProperty] private bool semPontos;

    public string DicaHorario => PontoSelecionado is null
        ? "Escolha um local para ver o horário de funcionamento."
        : $"Funcionamento: {PontoSelecionado.TextoHorario}";

    [RelayCommand]
    private async Task CarregarAsync()
    {
        if (Carregando) return;
        Carregando = true;
        SemPontos = false;
        try
        {
            var (lista, erro) = await _encontroService.ListarPontosAsync();
            if (erro is not null)
            {
                await Shell.Current.DisplayAlert("Encontro", $"Não foi possível carregar os locais.\n{erro}", "OK");
                return;
            }

            Pontos.Clear();
            foreach (var p in lista) Pontos.Add(p);
            SemPontos = Pontos.Count == 0;
        }
        finally { Carregando = false; }
    }

    [RelayCommand]
    private async Task EnviarAsync()
    {
        if (PontoSelecionado is null)
        {
            await Shell.Current.DisplayAlert("Encontro", "Escolha o local do encontro.", "OK");
            return;
        }

        if (Data is not DateTime dia ||
            HoraSelecionada is null ||
            !TimeSpan.TryParse(HoraSelecionada, CultureInfo.InvariantCulture, out var hora))
        {
            await Shell.Current.DisplayAlert("Encontro", "Escolha o dia e o horário.", "OK");
            return;
        }

        var local = DateTime.SpecifyKind(dia.Date + hora, DateTimeKind.Local);
        if (local <= DateTime.Now.AddMinutes(30))
        {
            await Shell.Current.DisplayAlert("Encontro",
                "Escolha um horário com pelo menos 30 minutos de antecedência.", "OK");
            return;
        }

        var resposta = await _encontroService.ProporAsync(
            IdMatch, PontoSelecionado.IdPonto, new DateTimeOffset(local));

        if (resposta.Erro is not null)
        {
            await Shell.Current.DisplayAlert("Encontro", resposta.Erro, "OK");
            return;
        }

        await Shell.Current.DisplayAlert("Encontro", "Proposta enviada! Avisamos a outra pessoa.", "OK");
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private Task VoltarAsync() => Shell.Current.GoToAsync("..");
}