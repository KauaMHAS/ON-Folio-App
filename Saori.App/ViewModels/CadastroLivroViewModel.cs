using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Services;
using static Android.Icu.Text.CaseMap;

namespace Saori.App.ViewModels;

public partial class CadastroLivroViewModel : ObservableObject
{
    private readonly LivroService _livroService;
    public CadastroLivroViewModel(LivroService livroService) => _livroService = livroService;

    [ObservableProperty] private string titulo = string.Empty;
    [ObservableProperty] private string autor = string.Empty;
    [ObservableProperty] private string genero = string.Empty;
    [ObservableProperty] private string estado = "Usado";

    [ObservableProperty] private ImageSource? fotoPreview;
    private FileResult? _fotoSelecionada;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemErro))]
    private string mensagemErro = string.Empty;
    public bool TemErro => !string.IsNullOrEmpty(MensagemErro);

    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private async Task EscolherFotoAsync()
    {
        try
        {
            var resultado = await MediaPicker.Default.PickPhotoAsync();
            if (resultado is null) return;

            _fotoSelecionada = resultado;
            FotoPreview = ImageSource.FromFile(resultado.FullPath);
        }
        catch
        {
            MensagemErro = "Não foi possível acessar a galeria.";
        }
    }

    [RelayCommand]
    private async Task TirarFotoAsync()
    {
        if (!MediaPicker.Default.IsCaptureSupported)
        {
            MensagemErro = "Este dispositivo não tem câmera disponível.";
            return;
        }

        try
        {
            var resultado = await MediaPicker.Default.CapturePhotoAsync();
            if (resultado is null) return;

            _fotoSelecionada = resultado;
            FotoPreview = ImageSource.FromFile(resultado.FullPath);
        }
        catch
        {
            MensagemErro = "Não foi possível acessar a câmera.";
        }
    }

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
        var (sucesso, erro) = await _livroService.CadastrarAsync(Titulo, Autor, Genero, Estado, _fotoSelecionada);
        Carregando = false;

        if (!sucesso) { MensagemErro = erro ?? "Erro ao cadastrar livro."; return; }

        await Shell.Current.GoToAsync("..");
    }
}