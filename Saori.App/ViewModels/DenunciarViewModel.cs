using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;
using Saori.App.Services;

namespace Saori.App.ViewModels;

/// <summary>Denunciar um usuário: vira um chamado "Denúncia" no suporte.</summary>
[QueryProperty(nameof(IdLeitor), "idLeitor")]
[QueryProperty(nameof(Nome), "nome")]
[QueryProperty(nameof(IdMatch), "idMatch")]
public partial class DenunciarViewModel : ObservableObject
{
    private readonly BloqueioService _servico;
    public DenunciarViewModel(BloqueioService servico) => _servico = servico;

    [ObservableProperty] private int idLeitor;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Titulo))]
    [NotifyPropertyChangedFor(nameof(TextoBloquear))]
    private string nome = string.Empty;

    [ObservableProperty] private int idMatch;

    public string Titulo => $"Denunciar {Nome}";
    public string TextoBloquear => $"Também bloquear {Nome}";

    public ObservableCollection<OpcaoCategoria> Motivos { get; } =
        new(BloqueioService.MotivosDenuncia.Select(m => new OpcaoCategoria { Nome = m }));

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ContadorDescricao))]
    private string descricao = string.Empty;

    public string ContadorDescricao => $"{Descricao?.Length ?? 0}/1500";

    [ObservableProperty] private bool tambemBloquear = true;
    [ObservableProperty] private bool enviando;

    [RelayCommand]
    private void EscolherMotivo(OpcaoCategoria motivo)
    {
        foreach (var m in Motivos) m.Selecionada = m == motivo;
    }

    [RelayCommand]
    private void AlternarBloquear() => TambemBloquear = !TambemBloquear;

    [RelayCommand]
    private async Task EnviarAsync()
    {
        if (Enviando) return;

        var motivo = Motivos.FirstOrDefault(m => m.Selecionada)?.Nome;
        if (motivo is null)
        {
            await Shell.Current.DisplayAlert("Denunciar", "Escolha um motivo.", "OK");
            return;
        }

        Enviando = true;
        var erro = await _servico.DenunciarAsync(IdLeitor, motivo, Descricao?.Trim(),
            IdMatch == 0 ? null : IdMatch, TambemBloquear);
        Enviando = false;

        if (erro is not null)
        {
            await Shell.Current.DisplayAlert("Denunciar", erro, "OK");
            return;
        }

        await Shell.Current.DisplayAlert("Denúncia enviada",
            "Obrigado por avisar. Nossa equipe vai analisar, e você pode acompanhar em Ajuda e suporte > Meus chamados." +
            (TambemBloquear ? $"\n\n{Nome} também foi bloqueado(a)." : ""),
            "OK");

        if (TambemBloquear) await Shell.Current.GoToAsync("//app/trocas");
        else await Shell.Current.GoToAsync("..");
    }

    [RelayCommand] private Task VoltarAsync() => Shell.Current.GoToAsync("..");
}
