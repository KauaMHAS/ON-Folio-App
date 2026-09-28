using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Services;

namespace Saori.App.ViewModels;

// Representa uma foto escolhida, ainda não enviada
public partial class FotoSelecionada : ObservableObject
{
    public FileResult Arquivo { get; }
    public ImageSource Preview { get; }

    public FotoSelecionada(FileResult arquivo, ImageSource preview)
    {
        Arquivo = arquivo;
        Preview = preview;
    }
}

public partial class CadastroLivroViewModel : ObservableObject
{
    private readonly LivroService _livroService;
    public CadastroLivroViewModel(LivroService livroService) => _livroService = livroService;

    private const int MaxFotos = 5;

    [ObservableProperty] private string titulo = string.Empty;
    [ObservableProperty] private string autor = string.Empty;
    [ObservableProperty] private string genero = "Romance";
    [ObservableProperty] private string estado = "Usado";

    [ObservableProperty] private string idioma = "Português";
    [ObservableProperty] private string faixaEtaria = "Adulto";

    public List<string> IdiomasDisponiveis { get; } = new() { "Português", "Inglês", "Espanhol", "Francês", "Alemão", "Italiano", "Japonês" };
    public List<string> FaixasEtariasDisponiveis { get; } = new() { "Infantil", "Juvenil", "Adulto" };
    public List<string> GenerosDisponiveis { get; } = new()
    {
        "Romance", "Ficção Científica", "Fantasia", "Terror", "Suspense",
        "Drama", "Biografia", "Autoajuda", "Infantil", "Juvenil",
        "Didático/Acadêmico", "Poesia", "Quadrinhos/HQ", "Outro"
    };

    public ObservableCollection<FotoSelecionada> Fotos { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemErro))]
    private string mensagemErro = string.Empty;
    public bool TemErro => !string.IsNullOrEmpty(MensagemErro);

    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private async Task EscolherFotoAsync()
    {
        if (Fotos.Count >= MaxFotos)
        {
            MensagemErro = $"Máximo de {MaxFotos} fotos por livro.";
            return;
        }

        try
        {
            var resultado = await MediaPicker.Default.PickPhotoAsync();
            if (resultado is null) return;

            Fotos.Add(new FotoSelecionada(resultado, ImageSource.FromFile(resultado.FullPath)));
        }
        catch
        {
            MensagemErro = "Não foi possível acessar a galeria.";
        }
    }

    [RelayCommand]
    private async Task TirarFotoAsync()
    {
        if (Fotos.Count >= MaxFotos)
        {
            MensagemErro = $"Máximo de {MaxFotos} fotos por livro.";
            return;
        }

        if (!MediaPicker.Default.IsCaptureSupported)
        {
            MensagemErro = "Este dispositivo não tem câmera disponível.";
            return;
        }

        try
        {
            var resultado = await MediaPicker.Default.CapturePhotoAsync();
            if (resultado is null) return;

            Fotos.Add(new FotoSelecionada(resultado, ImageSource.FromFile(resultado.FullPath)));
        }
        catch
        {
            MensagemErro = "Não foi possível acessar a câmera.";
        }
    }

    [RelayCommand]
    private void RemoverFoto(FotoSelecionada foto) => Fotos.Remove(foto);

    [RelayCommand]
    private async Task CadastrarAsync()
    {
        MensagemErro = string.Empty;

        if (string.IsNullOrWhiteSpace(Titulo) || string.IsNullOrWhiteSpace(Autor))
        {
            MensagemErro = "Título e autor são obrigatórios.";
            return;
        }

        Carregando = true;
        var arquivos = Fotos.Select(f => f.Arquivo).ToList();
        var (sucesso, erro) = await _livroService.CadastrarAsync(Titulo, Autor, Genero, Estado, arquivos);
        Carregando = false;

        if (!sucesso) { MensagemErro = erro ?? "Erro ao cadastrar livro."; return; }

        await Shell.Current.GoToAsync("..");
    }
}