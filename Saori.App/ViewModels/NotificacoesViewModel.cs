using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

public partial class NotificacoesViewModel : ObservableObject
{
    private readonly NotificacaoService _service;
    public NotificacoesViewModel(NotificacaoService service) => _service = service;

    public ObservableCollection<NotificacaoDto> Notificacoes { get; } = new();

    [ObservableProperty] private bool carregando;
    [ObservableProperty] private bool temNaoLidas;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        var lista = await _service.ListarAsync();
        Carregando = false;

        Notificacoes.Clear();
        foreach (var n in lista) Notificacoes.Add(n);
        TemNaoLidas = lista.Any(n => !n.Lida);
    }

    [RelayCommand]
    private async Task AbrirAsync(NotificacaoDto n)
    {
        if (!n.Lida) await _service.MarcarLidaAsync(n.IdNotificacao);

        switch (n.Tipo)
        {
            case "match":
            case "mensagem":
            case "confirmacao":
            case "encontro":
                if (n.ReferenciaId is int id) await Shell.Current.GoToAsync($"chat?idMatch={id}");
                break;

            case "suporte":
                if (n.ReferenciaId is int idChamado) await Shell.Current.GoToAsync($"chamado?idChamado={idChamado}");
                break;

            case "concluida":
            case "avaliacao":
                await Shell.Current.GoToAsync("//app/trocas");
                break;
        }
    }

    [RelayCommand]
    private async Task MarcarTodasAsync()
    {
        await _service.MarcarTodasAsync();
        await CarregarAsync();
    }

    [RelayCommand]
    private async Task VoltarAsync() => await Shell.Current.GoToAsync("..");
}