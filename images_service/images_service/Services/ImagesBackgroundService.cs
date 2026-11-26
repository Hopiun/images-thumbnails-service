namespace images_service.Services;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using shared_library.HealthChecks;
using shared_library.RabbitMq;
using shared_library.RabbitMq.Core;
using shared_library.RabbitMq.Models;
using shared_library.Responses;

public sealed class ImagesBackgroundService : RabbitMqBackgroundService
{
    private readonly string[] _methods = { "Inspect", "Create" };

    private readonly Dictionary<string, Pair> _setups = new(StringComparer.OrdinalIgnoreCase);

    public ImagesBackgroundService(RabbitMqManager manager, RabbitMqConsumer consumer, RabbitMqPublisher publisher,
        IServiceScopeFactory scopeFactory, ILogger<ImagesBackgroundService> logger,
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
        Logger.LogInformation("Configuring RabbitMQ topology for images_service...");

        foreach (var pair in _setups)
            await manager.SetupAsync(pair.Value.Exchange, pair.Value.Queue, pair.Key);
    }

    protected override async Task RegisterWorkersAsync(RabbitMqConsumer consumer, CancellationToken stoppingToken)
    {
        Logger.LogInformation("Registering response queue workers...");

        await AddHandlerAsync<CorrelatedResponse<ImageProbe>>(
            consumingQueueName: _setups["inspect.response"].Queue.Name,
            handler: response =>
            {
                if (ThumbnailServiceClient.PendingInspects.TryRemove(response.CorrelationId, out var tcs))
                    tcs.TrySetResult(response.Payload);
                else
                    Logger.LogWarning("No pending Inspect request found for correlationId={CorrelationId}.", response.CorrelationId);
            });

        await AddHandlerAsync<CorrelatedResponse<ImageInfoDto>>(
            consumingQueueName: _setups["create.response"].Queue.Name,
            handler: response =>
            {
                if (ThumbnailServiceClient.PendingCreates.TryRemove(response.CorrelationId, out var tcs))
                    tcs.TrySetResult(response.Payload);
                else
                    Logger.LogWarning("No pending Create request found for correlationId={CorrelationId}.", response.CorrelationId);
            });
    }
}
