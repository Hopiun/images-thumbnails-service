namespace shared_library.RabbitMq.Models;

public sealed class Exchange
{
    private readonly List<string> _types = ["direct", "topic", "fanout", "headers"];

    public string Name { get; init; } = string.Empty;

    public string Type
    {
        get;
        set
        {
            if (!_types.Contains(value))
                    throw new ArgumentException("Passed invalid exchange type" +
                        "(must be one of the following: 'direct', 'topic', 'fanout', 'headers').");

            field = value;
        }
    } = "direct";

    public bool Durable { get; init; } = true;

    public bool AutoDelete { get; init; } = false;
}

public sealed record Queue(string Name, bool Durable = true, bool Exclusive = false, bool AutoDelete = false);

public sealed record Binding(string QueueName, string ExchangeName, string RoutingKey = "");

public sealed record Pair(Exchange Exchange, Queue Queue);