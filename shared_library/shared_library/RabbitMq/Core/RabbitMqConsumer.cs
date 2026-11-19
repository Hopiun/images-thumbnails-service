namespace shared_library.RabbitMq.Core;

using RabbitMQ.Client;
using shared_library.RabbitMq.EventHandlers;

public sealed class RabbitMqConsumer: IAsyncDisposable
{
    private readonly IConnection _connection;

    private readonly List<QueueWorker> _workers = new List<QueueWorker>();

    public RabbitMqConsumer(IConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        _connection = connection;
    }

    public async Task AddQueueWorker(MessageDeliveryEventHandler handler, params string[] queues)
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(queues);

        var channel = await _connection.CreateChannelAsync();

        _workers.Add(new QueueWorker(channel, handler, queues));
    }

    public async Task ConsumeAsync(bool autoAcknowledge = false)
    {
        foreach (var worker in _workers)
            await worker.ConsumeAsync(autoAcknowledge);
    }

    private bool _disposed;

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        foreach (var worker in _workers)
            await worker.DisposeAsync();
    }
}
