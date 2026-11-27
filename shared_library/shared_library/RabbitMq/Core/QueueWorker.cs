namespace shared_library.RabbitMq.Core;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using shared_library.RabbitMq.EventHandlers;

public sealed class QueueWorker : IAsyncDisposable
{
    private readonly IChannel _channel;

    private readonly AsyncEventingBasicConsumer _consumer;

    private readonly string[] _queues;

    public QueueWorker(IChannel channel, MessageDeliveryEventHandler handler, params string[] queues)
    {
        ArgumentNullException.ThrowIfNull(channel);
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(queues);

        _channel = channel;

        _consumer = new AsyncEventingBasicConsumer(channel);
        _consumer.ReceivedAsync += handler.HandleAsync;

        _queues = queues;
    }

    public async Task ConsumeAsync(bool autoAcknowledge = false)
    {
        foreach (string queue in _queues)
            await _channel.BasicConsumeAsync(queue, consumer: _consumer, autoAck: autoAcknowledge);
    }

    private bool _disposed;

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_channel != null)
        {
            try
            {
                if (_channel.IsOpen)
                    await _channel.CloseAsync();
            }
            catch (ObjectDisposedException) { }
            catch (Exception) { }

            _channel.Dispose();
        }
    }
}
