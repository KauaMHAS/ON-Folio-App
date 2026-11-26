using System.Threading.Channels;

namespace Saori.Api.Push;

/// <summary>Uma notificação que precisa virar push no celular.</summary>
public record ItemPush(int IdNotificacao, int LeitorId, string Tipo, int? ReferenciaId, string Mensagem);

/// <summary>
/// Fila em memória: a requisição só coloca o item aqui e responde na hora;
/// o envio para o Firebase acontece em segundo plano (EnvioPushWorker).
/// </summary>
public class FilaPush
{
    private readonly Channel<ItemPush> _canal = Channel.CreateBounded<ItemPush>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest });

    public void Enfileirar(ItemPush item) => _canal.Writer.TryWrite(item);

    public ChannelReader<ItemPush> Leitor => _canal.Reader;
}
