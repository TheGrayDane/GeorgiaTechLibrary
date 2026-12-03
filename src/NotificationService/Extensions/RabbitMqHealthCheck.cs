using Microsoft.Extensions.Diagnostics.HealthChecks;
using NotificationService.Messaging;

namespace NotificationService.Extensions;

public sealed class RabbitMqHealthCheck : IHealthCheck
{
    private readonly RabbitMqConnectionService _connectionService;

    public RabbitMqHealthCheck(
        RabbitMqConnectionService connectionService)
    {
        _connectionService = connectionService;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var result = _connectionService.IsConnected
            ? HealthCheckResult.Healthy(
                "RabbitMQ connection is available.")
            : HealthCheckResult.Unhealthy(
                "RabbitMQ connection is unavailable.");

        return Task.FromResult(result);
    }
}