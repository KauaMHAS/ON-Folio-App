using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

/// <summary>Formulário "Falar com o suporte".</summary>
public partial class NovoChamadoViewModel : ObservableObject
{
    private readonly SuporteService _suporte;
    private FileResult? _print;

    public NovoChamadoViewModel(SuporteService suporte) => _suporte = suporte;

    public ObservableCollection<OpcaoCategoria> Categorias { get; } = new()
    {
        new() { Icone = "🛠️", Nome = "Problema técnico" },
        new() { Icone = "👤", Nome = "Conta" },
        new() { Icone = "📚", Nome = "Troca/Match" },
        new() { Icone = "🚩", Nome = "Denúncia" },
        new() { Icone = "💡", Nome = "Sugestão" },
        new() { Icone = "💬", Nome = "Outro" }
    };

    [ObservableProperty] private string assunto = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ContadorDescricao))]
    private string descricao = string.Empty;

    public string ContadorDescricao => $"{Descricao?.Length ?? 0}/2000";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemPrint))]
    [NotifyPropertyChangedFor(nameof(SemPrint))]
    private ImageSource? printImagem;

    public bool TemPrint => PrintImagem is not null;
    public bool SemPrint => PrintImagem is null;

    [ObservableProperty] private bool enviando;

    public string InfoDispositivo { get; } = SuporteService.InfoDispositivo();

    [RelayCommand]
    private void EscolherCategoria(OpcaoCategoria opcao)
    {
        foreach (var c in Categorias) c.Selecionada = c == opcao;
    }

    [RelayCommand]
    private async Task EscolherPrintAsync()
    {
        try
        {
            var foto = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions { Title = "Escolha o print" });
            if (foto is null) return;

            _print = foto;
            var bytes = await LerBytesAsync(foto);
            PrintImagem = ImageSource.FromStream(() => new MemoryStream(bytes));
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Print", $"Não foi possível abrir a imagem: {ex.Message}", "OK");
        }
    }

    private static async Task<byte[]> LerBytesAsync(FileResult arquivo)
    {
        await using var stream = await arquivo.OpenReadAsync();
        using var memoria = new MemoryStream();
        await stream.CopyToAsync(memoria);
        return memoria.ToArray();
    }

    [RelayCommand]
    private void RemoverPrint()
    {
        _print = null;
        PrintImagem = null;
    }

    [RelayCommand]
    private async Task EnviarAsync()
    {
        if (Enviando) return;

        var categoria = Categorias.FirstOrDefault(c => c.Selecionada)?.Nome;
        var assunto = Assunto?.Trim() ?? "";
        var descricao = Descricao?.Trim() ?? "";

        string? aviso =
            categoria is null ? "Escolha uma categoria." :
            assunto.Length < 3 ? "Escreva um assunto (pelo menos 3 letras)." :
            descricao.Length < 10 ? "Conte o que aconteceu (pelo menos 10 caracteres)." :
            null;

        if (aviso is not null)
        {
            await Shell.Current.DisplayAlert("Falar com o suporte", aviso, "OK");
            return;
        }

        Enviando = true;
        var (idChamado, erro) = await _suporte.AbrirAsync(categoria!, assunto, descricao, _print);
        Enviando = false;

        if (idChamado is null)
        {
            await Shell.Current.DisplayAlert("Falar com o suporte", erro ?? "Não foi possível enviar.", "OK");
            return;
        }

        await Shell.Current.DisplayAlert("Chamado enviado ✅",
            "Recebemos sua mensagem. Você vai receber uma notificação quando o suporte responder.", "OK");

        // Troca o formulário pela conversa do chamado
        await Shell.Current.GoToAsync($"../chamado?idChamado={idChamado}");
    }

    [RelayCommand] private Task VoltarAsync() => Shell.Current.GoToAsync("..");
}
