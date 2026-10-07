using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public class OpcaoSelecionavel : ObservableObject
{
    public string Nome { get; set; } = string.Empty;
    private bool _selecionado;
    public bool Selecionado { get => _selecionado; set => SetProperty(ref _selecionado, value); }
}

public partial class PreferenciasLiterariasViewModel : ObservableObject
{
    private readonly PreferenciasService _service;
    public PreferenciasLiterariasViewModel(PreferenciasService service) => _service = service;

    public ObservableCollection<OpcaoSelecionavel> Generos { get; } = new(
        new[] { "Romance", "Ficção Científica", "Fantasia", "Terror", "Suspense", "Drama",
                "Biografia", "Autoajuda", "Infantil", "Juvenil", "Didático/Acadêmico", "Poesia", "Quadrinhos/HQ" }
        .Select(g => new OpcaoSelecionavel { Nome = g }));

    public ObservableCollection<OpcaoSelecionavel> Idiomas { get; } = new(
        new[] { "Português", "Inglês", "Espanhol", "Francês", "Alemão", "Italiano", "Japonês" }
        .Select(i => new OpcaoSelecionavel { Nome = i }));

    public List<string> FaixasEtarias { get; } = new() { "Todas", "Infantil", "Juvenil", "Adulto" };

    [ObservableProperty] private string novoAutor = string.Empty;
    public ObservableCollection<string> Autores { get; } = new();

    [ObservableProperty] private string novoBloqueioTitulo = string.Empty;
    [ObservableProperty] private string novoBloqueioAutor = string.Empty;
    public ObservableCollection<BloqueioDto> Bloqueios { get; } = new();

    [ObservableProperty] private string faixaEtariaSelecionada = "Todas";

    [ObservableProperty] private bool carregando;
    [ObservableProperty] private string mensagem = string.Empty;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var prefs = await _service.ObterAsync();
        Carregando = false;

        if (prefs is null) return;

        foreach (var g in Generos) g.Selecionado = prefs.Generos.Contains(g.Nome);
        foreach (var i in Idiomas) i.Selecionado = prefs.Idiomas.Contains(i.Nome);

        Autores.Clear();
        foreach (var a in prefs.Autores) Autores.Add(a);

        Bloqueios.Clear();
        foreach (var b in prefs.Bloqueios) Bloqueios.Add(b);

        FaixaEtariaSelecionada = prefs.FaixaEtariaPreferida ?? "Todas";
    }

    [RelayCommand]
    private async Task AdicionarAutorAsync()
    {
        if (string.IsNullOrWhiteSpace(NovoAutor)) return;
        Autores.Add(NovoAutor.Trim());
        NovoAutor = string.Empty;
        await SalvarAutoresAsync();
    }

    [RelayCommand]
    private async Task RemoverAutorAsync(string autor)
    {
        Autores.Remove(autor);
        await SalvarAutoresAsync();
    }

    [RelayCommand]
    private async Task AdicionarBloqueioAsync()
    {
        if (string.IsNullOrWhiteSpace(NovoBloqueioTitulo)) return;

        var sucesso = await _service.AdicionarBloqueioAsync(NovoBloqueioTitulo, NovoBloqueioAutor);
        if (sucesso)
        {
            Bloqueios.Add(new BloqueioDto { Titulo = NovoBloqueioTitulo, Autor = NovoBloqueioAutor });
            NovoBloqueioTitulo = string.Empty;
            NovoBloqueioAutor = string.Empty;
        }
    }

    [RelayCommand]
    private async Task RemoverBloqueioAsync(BloqueioDto bloqueio)
    {
        var sucesso = await _service.RemoverBloqueioAsync(bloqueio.IdBloqueio);
        if (sucesso) Bloqueios.Remove(bloqueio);
    }

    [RelayCommand]
    private async Task SalvarGenerosEIdiomasAsync()
    {
        Carregando = true;
        await _service.AtualizarGenerosAsync(Generos.Where(g => g.Selecionado).Select(g => g.Nome).ToList());
        await _service.AtualizarIdiomasAsync(Idiomas.Where(i => i.Selecionado).Select(i => i.Nome).ToList());
        await _service.AtualizarFaixaEtariaAsync(FaixaEtariaSelecionada == "Todas" ? null : FaixaEtariaSelecionada);
        Carregando = false;
        Mensagem = "Preferências salvas!";
    }

    private async Task SalvarAutoresAsync() => await _service.AtualizarAutoresAsync(Autores.ToList());

    [RelayCommand]
    private async Task VoltarAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}