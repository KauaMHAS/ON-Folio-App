using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

[QueryProperty(nameof(Troca), "troca")]
public partial class TrocaConcluidaViewModel : ObservableObject
{
    private readonly MatchService _matchService;
    public TrocaConcluidaViewModel(MatchService matchService) => _matchService = matchService;

    [ObservableProperty] private MatchDto? troca;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Estrela1), nameof(Estrela2), nameof(Estrela3),
                              nameof(Estrela4), nameof(Estrela5), nameof(TextoNota), nameof(PodeEnviar))]
    private int nota;

    [ObservableProperty] private string? comentario;
    [ObservableProperty] private bool enviando;

    // Depois de avaliar, a tela fica só para leitura
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PodeAvaliar), nameof(PodeEnviar), nameof(TextoNota), nameof(TemComentario))]
    private bool jaAvaliou;

    public bool PodeAvaliar => !JaAvaliou;
    public bool TemComentario => JaAvaliou && !string.IsNullOrWhiteSpace(Comentario);

    public string Estrela1 => Nota >= 1 ? "★" : "☆";
    public string Estrela2 => Nota >= 2 ? "★" : "☆";
    public string Estrela3 => Nota >= 3 ? "★" : "☆";
    public string Estrela4 => Nota >= 4 ? "★" : "☆";
    public string Estrela5 => Nota >= 5 ? "★" : "☆";

    public string TextoNota => JaAvaliou
        ? "Sua avaliação"
        : Nota switch
        {
            1 => "Ruim",
            2 => "Regular",
            3 => "Boa",
            4 => "Muito boa",
            5 => "Excelente",
            _ => "Toque nas estrelas para avaliar"
        };

    public bool PodeEnviar => Nota > 0 && !Enviando && !JaAvaliou;

    partial void OnTrocaChanged(MatchDto? value)
    {
        Nota = value?.MinhaNota ?? 0;
        Comentario = value?.MeuComentario;
        JaAvaliou = value?.MinhaNota is not null;
    }

    partial void OnEnviandoChanged(bool value) => OnPropertyChanged(nameof(PodeEnviar));

    [RelayCommand]
    private void DefinirNota(string valor)
    {
        if (JaAvaliou) return; // já enviada, não muda mais
        if (int.TryParse(valor, out var n)) Nota = n;
    }

    [RelayCommand]
    private async Task EnviarAvaliacaoAsync()
    {
        if (Troca is null || !PodeEnviar) return;

        Enviando = true;
        var (sucesso, erro) = await _matchService.AvaliarAsync(Troca.IdMatch, Nota, Comentario);
        Enviando = false;

        if (!sucesso)
        {
            await Shell.Current.DisplayAlert("Avaliação", erro ?? "Não foi possível enviar.", "OK");
            return;
        }

        Troca.MinhaNota = Nota;
        Troca.MeuComentario = Comentario;
        JaAvaliou = true;

        await Shell.Current.DisplayAlert("Avaliação enviada", "Obrigado por avaliar esta troca!", "OK");
    }

    [RelayCommand]
    private async Task VoltarAsync() => await Shell.Current.GoToAsync("..");

    [RelayCommand]
    private async Task AbrirConversaAsync()
    {
        if (Troca is null) return;
        await Shell.Current.GoToAsync($"chat?idMatch={Troca.IdMatch}");
    }
}