using Saori.App.Models;

namespace Saori.App.Views;

/// <summary>
/// Escolhe a bolha do chat: a minha (direita, roxa) ou a da outra pessoa (esquerda).
/// </summary>
public class MensagemTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Minha { get; set; }
    public DataTemplate? Dele { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
        => item is MensagemChatDto { EnviadaPorMim: true } ? Minha! : Dele!;
}
