namespace images_service.Services;

using shared_library.Extensions;
using shared_library.RabbitMq.Core;
using shared_library.Requests;
using shared_library.Responses;
using System.Collections.Concurrent;

public sealed class ThumbnailServiceClient : IThumbnailServiceClient
{
    internal static readonly ConcurrentDictionary<string, TaskCompletionSource<ImageProbe>> PendingInspects = new();

    internal static readonly ConcurrentDictionary<string, TaskCompletionSource<ImageInfoDto>> PendingCreates = new();

    private readonly string[] _methods = { "Inspect", "Create" };

    private readonly Dictionary<string, string> _requestRoutingKeys = new(StringComparer.OrdinalIgnoreCase);

    private readonly RabbitMqPublisher _publisher;

    public ThumbnailServiceClient(RabbitMqPublisher publisher)
    {
        ArgumentNullException.ThrowIfNull(publisher);
        _publisher = publisher;

        foreach(string method in _methods)
            _requestRoutingKeys[method] = $"{method.ToLowerInvariant()}.request";
    }

    public async Task<ImageProbe> InspectAsync(string fullPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);

        var correlationId = Guid.NewGuid().ToString();
        var tcs = new TaskCompletionSource<ImageProbe>(TaskCreationOptions.RunContinuationsAsynchronously);
        PendingInspects[correlationId] = tcs;

        try
        {
            string inspect = _methods.First(m => m == "Inspect");

            Console.WriteLine($"[ThumbnailServiceClient] Publishing Inspect request for correlationId={correlationId}, path={fullPath}");
            var message = new CorrelatedMessage<string>(correlationId, fullPath);
            await _publisher.PublishAsJsonAsync(inspect, _requestRoutingKeys[inspect], message);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(30));

            using var registration = cts.Token.Register(() =>
            {
                if (PendingInspects.TryRemove(correlationId, out var pendingTcs))
                    pendingTcs.TrySetCanceled(cts.Token);
            });

            var result = await tcs.Task;
            Console.WriteLine($"[ThumbnailServiceClient] Received Inspect response for correlationId={correlationId}");
            return result;
        }
        catch
        {
            PendingInspects.TryRemove(correlationId, out _);
            throw;
        }
    }

    public async Task<ImageInfoDto> CreateAsync(CreateThumbnailRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var correlationId = Guid.NewGuid().ToString();
        var tcs = new TaskCompletionSource<ImageInfoDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        PendingCreates[correlationId] = tcs;

        try
        {
            string create = _methods.First(m => m == "Create");
            
            var message = new CorrelatedMessage<CreateThumbnailRequest>(correlationId, request);
            await _publisher.PublishAsJsonAsync(create, _requestRoutingKeys[create], message);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(30));

            using var registration = cts.Token.Register(() =>
            {
                if (PendingCreates.TryRemove(correlationId, out var pendingTcs))
                    pendingTcs.TrySetCanceled(cts.Token);
            });

            return await tcs.Task;
        }
        catch
        {
            PendingCreates.TryRemove(correlationId, out _);
            throw;
        }
    }
}
