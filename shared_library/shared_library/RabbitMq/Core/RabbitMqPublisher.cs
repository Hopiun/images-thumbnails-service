namespace shared_library.RabbitMq.Core;

using RabbitMQ.Client;

public sealed class RabbitMqPublisher
{
    private readonly IConnection _connection;

    public RabbitMqPublisher(IConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        _connection = connection;
    }

    public async Task PublishAsync(string exchange, string routingKey, byte[] body, bool mandatory = false)
    {
        using var channel = await _connection.CreateChannelAsync();
        await channel.BasicPublishAsync(exchange, routingKey, mandatory, body);
    }
}
