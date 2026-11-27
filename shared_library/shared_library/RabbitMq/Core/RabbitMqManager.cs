namespace shared_library.RabbitMq.Core;

using RabbitMQ.Client;
using shared_library.RabbitMq.Models;

public sealed class RabbitMqManager
{
    private readonly IConnection _connection;

    public RabbitMqManager(IConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        _connection = connection;
    }

    public async Task DeclareExchangeAsync(Exchange exchange)
    {
        using var channel = await _connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync(exchange.Name, exchange.Type, exchange.Durable, exchange.AutoDelete);
    }

    public async Task DeclareQueueAsync(Queue queue)
    {
        using var channel = await _connection.CreateChannelAsync();
        await channel.QueueDeclareAsync(queue.Name, queue.Durable, queue.Exclusive, queue.AutoDelete);
    }

    public async Task QueueBindAsync(Binding binding)
    {
        using var channel = await _connection.CreateChannelAsync();
        await channel.QueueBindAsync(binding.QueueName, binding.ExchangeName, binding.RoutingKey);
    }

    /// <summary>
    /// Configures complete 3-components set: declares exchange, declares queue, and binds them together with a routing key.
    /// </summary>
    public async Task SetupAsync(Exchange exchange, Queue queue, string routingKey)
    {
        await DeclareExchangeAsync(exchange);
        await DeclareQueueAsync(queue);
        await QueueBindAsync(new Binding(queue.Name, exchange.Name, routingKey));
    }
}
