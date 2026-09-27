using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Saori.App.ViewModels;

public partial class BoasVindasViewModel : ObservableObject
{
    // Imagens dos cartões
    private readonly string[] imagens =
    {
        "historia_1.png",
        "historia_2.png",
        "historia_3.png"
    };

    // Imagens exibidas
    [ObservableProperty]
    private string imagemCentral = string.Empty;

    [ObservableProperty]
    private string imagemEsquerda = string.Empty;

    [ObservableProperty]
    private string imagemDireita = string.Empty;

    // Cartão selecionado
    [ObservableProperty]
    private int indiceAtual = 0;

    // Indicadores
    public bool PrimeiroSelecionado => IndiceAtual == 0;
    public bool SegundoSelecionado => IndiceAtual == 1;
    public bool TerceiroSelecionado => IndiceAtual == 2;

    public BoasVindasViewModel()
    {
        AtualizarCartoes();
    }

    // Avançar para o próximo cartão
    [RelayCommand]
    private void Proximo()
    {
        IndiceAtual = (IndiceAtual + 1) % imagens.Length;
        AtualizarCartoes();
    }

    // Voltar para o cartão anterior
    [RelayCommand]
    private void Anterior()
    {
        IndiceAtual = (IndiceAtual - 1 + imagens.Length) % imagens.Length;
        AtualizarCartoes();
    }

    // Atualizar imagens dos cartões
    private void AtualizarCartoes()
    {
        int esquerda = (IndiceAtual - 1 + imagens.Length) % imagens.Length;
        int direita = (IndiceAtual + 1) % imagens.Length;

        ImagemCentral = imagens[IndiceAtual];
        ImagemEsquerda = imagens[esquerda];
        ImagemDireita = imagens[direita];
    }

    // Atualizar indicadores quando o cartão mudar
    partial void OnIndiceAtualChanged(int value)
    {
        OnPropertyChanged(nameof(PrimeiroSelecionado));
        OnPropertyChanged(nameof(SegundoSelecionado));
        OnPropertyChanged(nameof(TerceiroSelecionado));
    }

    // Navegar para o LoginPage
    [RelayCommand]
    private async Task ComecarAsync()
    {
        await Shell.Current.GoToAsync("login");
    }
}