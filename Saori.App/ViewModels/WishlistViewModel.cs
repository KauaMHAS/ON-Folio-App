using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class WishlistViewModel : ObservableObject
{
    private readonly InteresseService _interesseService;
    public WishlistViewModel(InteresseService interesseService) => _interesseService = interesseService;

    public ObservableCollection<InteresseDto> Interesses { get; } = new();

    public List<string> GenerosDisponiveis { get; } = LivroDto.GenerosDisponiveis;

    [ObservableProperty] private string novoTitulo = string.Empty;
    [ObservableProperty] private string novoAutor = string.Empty;
    [ObservableProperty] private string novoGenero = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemErro))]
    private string mensagemErro = string.Empty;
    public bool TemErro => !string.IsNullOrEmpty(MensagemErro);

    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var lista = await _interesseService.ListarAsync();
        Carregando = false;

        Interesses.Clear();
        foreach (var item in lista) Interesses.Add(item);
    }

    [RelayCommand]
    private async Task AdicionarAsync()
    {
        MensagemErro = string.Empty;

        if (string.IsNullOrWhiteSpace(NovoTitulo))
        {
            MensagemErro = "Informe ao menos o título do livro.";
            return;
        }

        Carregando = true;
        var (sucesso, erro) = await _interesseService.AdicionarAsync(NovoTitulo, NovoAutor, NovoGenero);
        Carregando = false;

        if (!sucesso) { MensagemErro = erro ?? "Erro ao adicionar."; return; }

        NovoTitulo = string.Empty;
        NovoAutor = string.Empty;
        NovoGenero = string.Empty;

        await CarregarAsync();
    }

    [RelayCommand]
    private async Task RemoverAsync(InteresseDto item)
    {
        var sucesso = await _interesseService.RemoverAsync(item.IdInteresse);
        if (sucesso) Interesses.Remove(item);
    }
}