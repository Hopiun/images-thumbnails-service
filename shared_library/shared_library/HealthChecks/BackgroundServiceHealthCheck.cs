namespace shared_library.HealthChecks;

using Microsoft.Extensions.Diagnostics.HealthChecks;

public sealed class BackgroundServiceHealthCheck : IHealthCheck
{
    private volatile bool _isReady;

    public void MarkReady() => _isReady = true;

    public void MarkUnhealthy() => _isReady = false;

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var result = _isReady ? HealthCheckResult.Healthy("Background service is running and listening for messages.")
            : HealthCheckResult.Unhealthy("Background service has not started yet or has failed.");

        return Task.FromResult(result);
    }
}
