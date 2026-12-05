using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NotificationService.Messaging;
using NotificationService.Messaging.Consumers;

namespace NotificationService.Extensions;

public sealed class NotificationConsumerHealthCheck : IHealthCheck
{
    private readonly NotificationConsumer _consumer;
    private readonly NotificationConsumerOptions _options;

    public NotificationConsumerHealthCheck(
        NotificationConsumer consumer,
        IOptions<NotificationConsumerOptions> options)
    {
        _consumer = consumer;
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

        if (_consumer.IsSubscribed)
        {
            return Task.FromResult(
                HealthCheckResult.Healthy(
                    "Notification consumer subscription is active."));
        }

        return Task.FromResult(
            HealthCheckResult.Unhealthy(
                "Notification consumer subscription is unavailable."));
    }
}