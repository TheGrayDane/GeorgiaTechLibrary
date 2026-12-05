using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NotificationService.Messaging;
using NotificationService.Workers;

namespace NotificationService.Extensions;

public sealed class NotificationConsumerHealthCheck : IHealthCheck
{
    private readonly NotificationWorker _worker;
    private readonly NotificationConsumerOptions _options;

    public NotificationConsumerHealthCheck(
        NotificationWorker worker,
        IOptions<NotificationConsumerOptions> options)
    {
        _worker = worker;
        _options = options.Value;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return Task.FromResult(
                HealthCheckResult.Healthy(
                    "Notification consumer is disabled by configuration."));
        }

        return Task.FromResult(
            _worker.IsSubscribed
                ? HealthCheckResult.Healthy(
                    "Notification consumer subscription is active.")
                : HealthCheckResult.Unhealthy(
                    "Notification consumer subscription is unavailable."));
    }
}