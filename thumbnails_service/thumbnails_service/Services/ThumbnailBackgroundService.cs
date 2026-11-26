namespace thumbnails_service.Services;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using shared_library.HealthChecks;
using shared_library.RabbitMq;
using shared_library.RabbitMq.Core;
using shared_library.RabbitMq.Models;
using shared_library.Requests;
using shared_library.Responses;

public sealed class ThumbnailBackgroundService : RabbitMqBackgroundService<IThumbnailService>
{
    private readonly string[] _methods = { "Inspect", "Create" };

    private readonly Dictionary<string, Pair> _setups = new(StringComparer.OrdinalIgnoreCase);
 
    public ThumbnailBackgroundService(RabbitMqManager manager, RabbitMqConsumer consumer, RabbitMqPublisher publisher,
        IServiceScopeFactory scopeFactory, ILogger<ThumbnailBackgroundService> logger,
        BackgroundServiceHealthCheck healthCheck)
        : base(manager, consumer, publisher, scopeFactory, logger, healthCheck)
    {
        string[] keywords = { "request", "response" };
        string[] queues = { "Incoming", "Outcoming" };

        for (int i = 0; i < _methods.Length; i++)
        {
            for (int j = 0; j < keywords.Length; j++)
            {
                string routingKey = $"{_methods[i].ToLowerInvariant()}.{keywords[j]}";

                _setups[routingKey] = new Pair(
                    new Exchange { Name = _methods[i] }, 
                    new Queue($"{_methods[i]}{queues[j]}Queue"));
            }
        }
    }

    protected override async Task SetupTopologyAsync(RabbitMqManager manager, CancellationToken stoppingToken)
    {
        Logger.LogInformation("Configuring RabbitMQ topology (queues, exchanges, bindings)...");

        foreach (var pair in _setups)
            await manager.SetupAsync(pair.Value.Exchange, pair.Value.Queue, pair.Key);
    }

    protected override async Task RegisterWorkersAsync(RabbitMqConsumer consumer, CancellationToken stoppingToken)
    {
        Logger.LogInformation("Registering queue workers...");

        await AddHandlerAsync<CorrelatedMessage<string>, CorrelatedResponse<ImageProbe>>(
            consumingQueueName: _setups["inspect.request"].Queue.Name,
            responseExchangeName: _setups["inspect.response"].Exchange.Name,
            responseRoutingKey: "inspect.response",
            handler: (service, msg) =>
                new CorrelatedResponse<ImageProbe>(msg.CorrelationId, service.Inspect(msg.Payload)));

        await AddHandlerAsync<CorrelatedMessage<CreateThumbnailRequest>, CorrelatedResponse<ImageInfoDto>>(
            consumingQueueName: _setups["create.request"].Queue.Name,
            responseExchangeName: _setups["create.response"].Exchange.Name,
            responseRoutingKey: "create.response",
            handler: async (service, msg) =>
                new CorrelatedResponse<ImageInfoDto>(msg.CorrelationId, await service.CreateAsync(msg.Payload)));
    }
}
