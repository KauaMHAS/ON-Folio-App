using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;
using System.Collections.ObjectModel;


namespace Saori.App.ViewModels;

public class FotoEdicao
{
    public int IdFoto { get; init; }
    public ImageSource? Imagem { get; init; }
}

[QueryProperty(nameof(Livro), "livro")]
public partial class EditarLivroViewModel : ObservableObject
{
    private const int MaxFotos = 5;

    private static readonly FilePickerFileType TiposImagem = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        { DevicePlatform.Android, new[] { "image/jpeg", "image/png", "image/webp" } },
        { DevicePlatform.WinUI, new[] { ".jpg", ".jpeg", ".png", ".webp" } },
        { DevicePlatform.iOS, new[] { "public.image" } },
        { DevicePlatform.MacCatalyst, new[] { "public.image" } }
    });

    private readonly LivroService _livroService;
    private readonly AuthService _authService;

    public EditarLivroViewModel(LivroService livroService, AuthService authService)
    {
        _livroService = livroService;
        _authService = authService;
    }

    [ObservableProperty] private LivroDto? livro;
    [ObservableProperty] private string titulo = string.Empty;
    [ObservableProperty] private string autor = string.Empty;
    [ObservableProperty] private string genero = string.Empty;
    [ObservableProperty] private string estado = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemErro))]
    private string mensagemErro = string.Empty;
    public bool TemErro => !string.IsNullOrEmpty(MensagemErro);

    [ObservableProperty] private bool carregando;

    public List<string> GenerosDisponiveis => LivroDto.GenerosDisponiveis;
    public ObservableCollection<FotoEdicao> Fotos { get; } = new();

    partial void OnLivroChanged(LivroDto? value)
    {
        if (value is null) return;

        Titulo = value.Titulo;
        Autor = value.Autor;
        Genero = value.Genero;
        Estado = value.Estado;
        MensagemErro = string.Empty;

        _ = CarregarFotosAsync(value.FotosUrls, value.FotosIds);
    }

    private async Task CarregarFotosAsync(IReadOnlyList<string> urls, IReadOnlyList<int> ids)
    {
        try
        {
            var total = Math.Min(urls.Count, ids.Count);
            var lista = new List<FotoEdicao>();

            for (int i = 0; i < total; i++)
                lista.Add(new FotoEdicao { IdFoto = ids[i], Imagem = await _authService.BaixarImagemAsync(urls[i]) });

            Fotos.Clear();
            foreach (var f in lista) Fotos.Add(f);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EDITAR LIVRO] {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task SalvarAsync()
    {
        MensagemErro = string.Empty;

        if (Livro is null) return;
        if (string.IsNullOrWhiteSpace(Titulo) || string.IsNullOrWhiteSpace(Autor))
        {
            MensagemErro = "Título e autor são obrigatórios.";
            return;
        }

        Carregando = true;
        var (sucesso, erro) = await _livroService.EditarAsync(Livro.IdLivro, Titulo, Autor, Genero, Estado);
        Carregando = false;

        if (!sucesso) { MensagemErro = erro ?? "Não foi possível salvar."; return; }

        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task RemoverFotoAsync(FotoEdicao foto)
    {
        if (Livro is null) return;

        var ok = await Shell.Current.DisplayAlert("Remover foto", "Remover esta foto do livro?", "Remover", "Cancelar");
        if (!ok) return;

        var (sucesso, erro) = await _livroService.RemoverFotoAsync(Livro.IdLivro, foto.IdFoto);
        if (!sucesso) { MensagemErro = erro ?? "Não foi possível remover."; return; }

        Fotos.Remove(foto);
    }

    [RelayCommand]
    private async Task AdicionarFotosAsync()
    {
        if (Livro is null) return;
        MensagemErro = string.Empty;

        var vagas = MaxFotos - Fotos.Count;
        if (vagas <= 0) { MensagemErro = $"Máximo de {MaxFotos} fotos por livro."; return; }

        try
        {
            var escolhidos = await FilePicker.Default.PickMultipleAsync(new PickOptions
            {
                PickerTitle = "Escolha as fotos do livro",
                FileTypes = TiposImagem
            });
            if (escolhidos is null) return;

            var lista = escolhidos.Take(vagas).ToList();
            if (lista.Count == 0) return;

            Carregando = true;
            var (atualizado, erro) = await _livroService.AdicionarFotosAsync(Livro.IdLivro, lista);
            Carregando = false;

            if (atualizado is null) { MensagemErro = erro ?? "Não foi possível enviar as fotos."; return; }

            await CarregarFotosAsync(atualizado.FotosUrls, atualizado.FotosIds);
        }
        catch (Exception ex)
        {
            Carregando = false;
            System.Diagnostics.Debug.WriteLine($"[EDITAR LIVRO] {ex}");
            MensagemErro = "Não foi possível abrir o seletor de arquivos.";
        }
    }

    [RelayCommand]
    private async Task VoltarAsync() => await Shell.Current.GoToAsync("..");
}