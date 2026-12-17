using System.Threading.Channels;

namespace KanbanApp.Backend.Services;

public class CardChangeQueue
{
    private const int Capacity = 1000;

    private readonly Channel<CardChange> _channel = Channel.CreateBounded<CardChange>(
        new BoundedChannelOptions(Capacity) { FullMode = BoundedChannelFullMode.DropOldest });

    public void Enqueue(CardChange change) => _channel.Writer.TryWrite(change);

    public IAsyncEnumerable<CardChange> ReadAllAsync(CancellationToken cancellationToken)
        => _channel.Reader.ReadAllAsync(cancellationToken);
}
