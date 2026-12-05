using Microsoft.Extensions.Diagnostics.HealthChecks;
using NotificationService.Workers;

namespace NotificationService.Extensions;

public sealed class RabbitMqHealthCheck : IHealthCheck
{
    private readonly NotificationWorker _worker;

    public RabbitMqHealthCheck(NotificationWorker worker)
    {
        _worker = worker;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var result = _worker.IsConnected
            ? HealthCheckResult.Healthy(
                "RabbitMQ connection is available.")
            : HealthCheckResult.Unhealthy(
                "RabbitMQ connection is unavailable.");

        return Task.FromResult(result);
    }
}