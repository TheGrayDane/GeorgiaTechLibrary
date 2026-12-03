using Microsoft.Extensions.Diagnostics.HealthChecks;
using NotificationService.Data;

namespace NotificationService.Extensions;

public class NotificationDatabaseHealthCheck : IHealthCheck
{
    private readonly IServiceScopeFactory _scopeFactory;

    public NotificationDatabaseHealthCheck(
        IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NotificationDbContext>();

        var canConnect = await dbContext.Database
            .CanConnectAsync(cancellationToken);

        return canConnect
            ? HealthCheckResult.Healthy(
                "NotificationDb is available.")
            : HealthCheckResult.Unhealthy(
                "NotificationDb is unavailable.");
    }
}