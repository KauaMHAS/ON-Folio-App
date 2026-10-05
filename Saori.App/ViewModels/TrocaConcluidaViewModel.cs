using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Saori.App.Models;

namespace Saori.App.ViewModels;

[QueryProperty(nameof(Troca), "troca")]
public partial class TrocaConcluidaViewModel : ObservableObject
{
    [ObservableProperty] private MatchDto? troca;

    [RelayCommand]
    private async Task VoltarAsync() => await Shell.Current.GoToAsync("..");

    [RelayCommand]
    private async Task AbrirConversaAsync()
    {
        if (Troca is null) return;
        await Shell.Current.GoToAsync($"chat?idMatch={Troca.IdMatch}");
    }
}