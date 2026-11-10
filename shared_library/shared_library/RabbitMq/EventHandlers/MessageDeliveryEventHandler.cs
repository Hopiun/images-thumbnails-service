namespace shared_library.RabbitMq.EventHandlers;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

public class MessageDeliveryEventHandler
{
    protected AsyncEventHandler<BasicDeliverEventArgs> Handler { get; init; }

    public MessageDeliveryEventHandler(AsyncEventHandler<BasicDeliverEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        Handler = handler;
    }

    public virtual async Task HandleAsync(object sender, BasicDeliverEventArgs eventArgs)
    {
        IChannel? channel = (sender as IChannel) ?? (sender as AsyncEventingBasicConsumer)?.Channel;

        try
        {
            if (channel is null)
                throw new ArgumentException($"The sender of type {sender?.GetType().FullName} is neither IChannel nor AsyncEventingBasicConsumer", nameof(sender));

            if (Handler is not null)
            {
                await Handler.Invoke(channel, eventArgs);
            }

            await AcknowledgeAsync(channel, eventArgs);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[RabbitMQ Error] Error in MessageDeliveryEventHandler: {ex}");
            if (channel is not null)
                await NoAcknowledgeAsync(channel, eventArgs);
        }
    }

    protected async Task AcknowledgeAsync(IChannel channel, BasicDeliverEventArgs eventArgs, bool multiple = false)
        => await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple);

    protected async Task NoAcknowledgeAsync(IChannel channel, BasicDeliverEventArgs eventArgs, bool multiple = false, bool requeue = false)
        => await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple, requeue);
}
