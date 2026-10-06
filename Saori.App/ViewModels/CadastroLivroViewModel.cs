using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;
using System.Collections.ObjectModel;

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
    private const long LimiteBytesFoto = 10 * 1024 * 1024; // 10 MB por imagem

    private static readonly string[] ExtensoesImagem = { ".jpg", ".jpeg", ".png", ".webp" };

    private static readonly FilePickerFileType TiposImagem = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        { DevicePlatform.Android, new[] { "image/jpeg", "image/png", "image/webp" } },
        { DevicePlatform.WinUI, new[] { ".jpg", ".jpeg", ".png", ".webp" } },
        { DevicePlatform.iOS, new[] { "public.image" } },
        { DevicePlatform.MacCatalyst, new[] { "public.image" } }
    });

    [ObservableProperty] private string titulo = string.Empty;
    [ObservableProperty] private string autor = string.Empty;
    [ObservableProperty] private string genero = "Romance";
    [ObservableProperty] private string estado = "Usado";

    [ObservableProperty] private string idioma = "Português";
    [ObservableProperty] private string faixaEtaria = "Adulto";

    public List<string> IdiomasDisponiveis { get; } = new() { "Português", "Inglês", "Espanhol", "Francês", "Alemão", "Italiano", "Japonês" };
    public List<string> FaixasEtariasDisponiveis { get; } = new() { "Infantil", "Juvenil", "Adulto" };
    public List<string> GenerosDisponiveis { get; } = LivroDto.GenerosDisponiveis;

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

    // Abre o seletor de arquivos do sistema (pastas como Downloads e Documentos)
    [RelayCommand]
    private async Task EscolherArquivoAsync()
    {
        MensagemErro = string.Empty;

        var vagas = MaxFotos - Fotos.Count;
        if (vagas <= 0)
        {
            MensagemErro = $"Máximo de {MaxFotos} fotos por livro.";
            return;
        }

        try
        {
            var escolhidos = await FilePicker.Default.PickMultipleAsync(new PickOptions
            {
                PickerTitle = "Escolha as imagens do livro",
                FileTypes = TiposImagem
            });

            if (escolhidos is null) return;

            var lista = escolhidos.ToList();
            var ignoradas = 0;

            foreach (var arquivo in lista.Take(vagas))
            {
                var extensao = Path.GetExtension(arquivo.FileName).ToLowerInvariant();
                if (!ExtensoesImagem.Contains(extensao)) { ignoradas++; continue; }

                await using var stream = await arquivo.OpenReadAsync();
                if (stream.CanSeek && stream.Length > LimiteBytesFoto) { ignoradas++; continue; }

                Fotos.Add(new FotoSelecionada(arquivo, ImageSource.FromFile(arquivo.FullPath)));
            }

            if (lista.Count > vagas)
                MensagemErro = $"Só cabem {MaxFotos} fotos. As que passaram do limite foram ignoradas.";
            else if (ignoradas > 0)
                MensagemErro = "Algumas imagens foram ignoradas (use JPG, PNG ou WEBP de até 10 MB).";
        }
        catch (PermissionException)
        {
            MensagemErro = "Permissão negada para acessar os arquivos.";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[CADASTRO LIVRO] {ex}");
            MensagemErro = "Não foi possível abrir o seletor de arquivos.";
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
    private async Task VoltarAsync() => await Shell.Current.GoToAsync("..");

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