namespace shared_library.RabbitMq;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using shared_library.Extensions;
using shared_library.HealthChecks;
using shared_library.RabbitMq.Core;
using shared_library.RabbitMq.EventHandlers;

public abstract class RabbitMqBackgroundService : BackgroundService
{
    protected RabbitMqManager Manager { get; }

    protected RabbitMqConsumer Consumer { get; }

    protected RabbitMqPublisher Publisher { get; }

    protected IServiceScopeFactory ScopeFactory { get; }

    protected ILogger Logger { get; }

    private readonly BackgroundServiceHealthCheck? _healthCheck;

    protected RabbitMqBackgroundService(RabbitMqManager manager, RabbitMqConsumer consumer, RabbitMqPublisher publisher,
        IServiceScopeFactory scopeFactory, ILogger logger, BackgroundServiceHealthCheck? healthCheck = null)
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(consumer);
        ArgumentNullException.ThrowIfNull(publisher);
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(logger);

        Manager = manager;
        Consumer = consumer;
        Publisher = publisher;
        ScopeFactory = scopeFactory;
        Logger = logger;
        _healthCheck = healthCheck;
    }

    protected virtual Task SetupTopologyAsync(RabbitMqManager manager, CancellationToken stoppingToken) => Task.CompletedTask;

    protected abstract Task RegisterWorkersAsync(RabbitMqConsumer consumer, CancellationToken stoppingToken);

    /// <summary>
    /// Registers a worker that automatically deserializes incoming JSON messages into <typeparamref name="TMessage"/>
    /// and invokes the provided asynchronous handler.
    /// </summary>
    protected async Task AddHandlerAsync<TMessage>(string consumingQueueName, Func<TMessage, Task> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(consumingQueueName);
        ArgumentNullException.ThrowIfNull(handler);

        await Consumer.AddQueueWorker(
            new MessageDeliveryEventHandler(async (sender, args) =>
            {
                var message = UtilityJsonExtensions.DeserializeJsonBody<TMessage>(args.Body.ToArray());

                if (message is null)
                {
                    Logger.LogWarning("Received null or malformed message of type {MessageType} on queue '{Queue}'.", 
                        typeof(TMessage).Name, consumingQueueName);
                    return;
                }

                await handler(message);
            }),
            queues: consumingQueueName);
    }

    /// <summary>
    /// Registers a worker that automatically deserializes incoming JSON messages into <typeparamref name="TMessage"/>
    /// and invokes the provided synchronous action.
    /// </summary>
    protected Task AddHandlerAsync<TMessage>(string consumingQueueName, Action<TMessage> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return AddHandlerAsync<TMessage>(consumingQueueName, message =>
        {
            handler(message);
            return Task.CompletedTask;
        });
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Logger.LogInformation("{ServiceName} is starting...", GetType().Name);

        try
        {
            // 1. Declare exchanges, queues and bindings
            await SetupTopologyAsync(Manager, stoppingToken);

            // 2. Register workers for queues that are consumed by the Consumer
            await RegisterWorkersAsync(Consumer, stoppingToken);

            // 3. Start consuming messages
            await Consumer.ConsumeAsync();

            Logger.LogInformation("{ServiceName} started and is listening for messages.", GetType().Name);

            // 4. Signal to the health check that startup is complete
            _healthCheck?.MarkReady();

            // Wait until the service is stopped
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            Logger.LogInformation("{ServiceName} is stopping gracefully.", GetType().Name);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Fatal error occurred in {ServiceName}.", GetType().Name);

            _healthCheck?.MarkUnhealthy();

            throw;
        }
        finally
        {
            try
            {
                await Consumer.DisposeAsync();
            }
            catch { }
        }
    }
}

/// <summary>
/// Generic RabbitMQ background service tied to a specific domain service <typeparamref name="TService"/>.
/// Provides scoped execution and automatic JSON deserialization/serialization for request-response handlers.
/// </summary>
public abstract class RabbitMqBackgroundService<TService> : RabbitMqBackgroundService where TService : notnull
{
    protected RabbitMqBackgroundService(RabbitMqManager manager, RabbitMqConsumer consumer, RabbitMqPublisher publisher,
        IServiceScopeFactory scopeFactory, ILogger logger,
        BackgroundServiceHealthCheck? healthCheck = null)
        : base(manager, consumer, publisher, scopeFactory, logger, healthCheck)
    {
    }

    /// <summary>
    /// Registers a worker that deserializes <typeparamref name="TRequest"/>, invokes an asynchronous service method,
    /// and publishes the <typeparamref name="TResponse"/> back as JSON.
    /// </summary>
    protected async Task AddHandlerAsync<TRequest, TResponse>(string consumingQueueName, string responseExchangeName, 
        string responseRoutingKey, Func<TService, TRequest, Task<TResponse>> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(consumingQueueName);
        ArgumentNullException.ThrowIfNull(handler);

        await Consumer.AddQueueWorker(
            new MessageDeliveryEventHandler(async (sender, args) =>
            {
                var request = UtilityJsonExtensions.DeserializeJsonBody<TRequest>(args.Body.ToArray());

                if (request is null)
                    throw new ArgumentNullException(nameof(request), $"Failed to deserialize message body to {typeof(TRequest).Name}");

                using var scope = ScopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<TService>();

                var response = await handler(service, request);

                if (response is not null)
                    await Publisher.PublishAsJsonAsync(responseExchangeName, responseRoutingKey, response);
            }),
            queues: consumingQueueName);
    }

    /// <summary>
    /// Registers a worker that deserializes <typeparamref name="TRequest"/>, invokes a synchronous service method,
    /// and publishes the <typeparamref name="TResponse"/> back as JSON.
    /// </summary>
    protected Task AddHandlerAsync<TRequest, TResponse>(string consumingQueueName, string responseExchangeName, 
        string responseRoutingKey, Func<TService, TRequest, TResponse> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return AddHandlerAsync<TRequest, TResponse>(consumingQueueName, responseExchangeName, responseRoutingKey, 
            (service, request) => Task.FromResult(handler(service, request)));
    }

    protected async Task AddHandlerAsync<TRequest>(string consumingQueueName, Func<TService, TRequest, Task> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(consumingQueueName);
        ArgumentNullException.ThrowIfNull(handler);

        await Consumer.AddQueueWorker(
            new MessageDeliveryEventHandler(async (sender, args) =>
            {
                var request = UtilityJsonExtensions.DeserializeJsonBody<TRequest>(args.Body.ToArray());

                if (request is null)
                    throw new ArgumentNullException(nameof(request), $"Failed to deserialize message body to {typeof(TRequest).Name}");

                using var scope = ScopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<TService>();

                await handler(service, request);
            }),
            queues: consumingQueueName);
    }
}
