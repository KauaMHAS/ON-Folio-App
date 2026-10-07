using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class LivrosViewModel : ObservableObject
{
    private readonly LivroService _livroService;
    public LivrosViewModel(LivroService livroService) => _livroService = livroService;

    public ObservableCollection<LivroDto> Livros { get; } = new();

    [ObservableProperty] private bool carregando;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var lista = await _livroService.ObterMeusLivrosAsync();
        Carregando = false;

        Livros.Clear();
        foreach (var l in lista) Livros.Add(l);
    }

    [RelayCommand]
    private async Task AdicionarAsync() => await Shell.Current.GoToAsync("cadastro-livro");

    [RelayCommand]
    private async Task AbrirOpcoesAsync(LivroDto livro)
    {
        var opcao = await Shell.Current.DisplayActionSheet(
            livro.Titulo, "Cancelar", null, "Editar", "Excluir");

        if (opcao != "Editar" && opcao != "Excluir") return;

        if (livro.Situacao != "Disponivel")
        {
            await Shell.Current.DisplayAlert("Livro em troca",
                "Livros em troca ou já trocados não podem ser editados nem excluídos.", "OK");
            return;
        }

        if (opcao == "Editar")
        {
            await Shell.Current.GoToAsync("editar-livro",
                new ShellNavigationQueryParameters { { "livro", livro } });
            return;
        }

        var confirmar = await Shell.Current.DisplayAlert("Excluir livro",
            $"Excluir \"{livro.Titulo}\"? Isso apaga também as fotos e não pode ser desfeito.",
            "Excluir", "Cancelar");
        if (!confirmar) return;

        var (sucesso, erro) = await _livroService.ExcluirAsync(livro.IdLivro);
        if (!sucesso)
        {
            await Shell.Current.DisplayAlert("Excluir livro", erro ?? "Não foi possível excluir.", "OK");
            return;
        }

        Livros.Remove(livro);
    }
}