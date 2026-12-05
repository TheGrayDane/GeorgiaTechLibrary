using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NotificationService.Extensions;
using NotificationService.Messaging;
using NotificationService.Workers;

namespace NotificationService.Tests;

public sealed class NotificationConsumerHealthCheckTests
{
    [Fact]
    public async Task DisabledConsumer_ReturnsHealthy()
    {
        using var services = new ServiceCollection()
            .BuildServiceProvider();

        var options = Options.Create(
            new NotificationConsumerOptions
            {
                Enabled = false
            });

        using var worker = CreateWorker(services, options);

        var healthCheck = new NotificationConsumerHealthCheck(
            worker, options);

        var result = await healthCheck.CheckHealthAsync(
            new HealthCheckContext());

        Assert.Equal(HealthStatus.Healthy, result.Status);

        Assert.Equal(
            "Notification consumer is disabled by configuration.",
            result.Description);

        Assert.False(worker.IsSubscribed);
    }

    [Fact]
    public async Task EnabledConsumerWithoutSubscription_ReturnsUnhealthy()
    {
        using var services = new ServiceCollection()
            .BuildServiceProvider();

        var options = Options.Create(
            new NotificationConsumerOptions
            {
                Enabled = true
            });

        using var worker = CreateWorker(services, options);

        var healthCheck = new NotificationConsumerHealthCheck(
            worker, options);

        var result = await healthCheck.CheckHealthAsync(
            new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);

        Assert.Equal(
            "Notification consumer subscription is unavailable.",
            result.Description);

        Assert.False(worker.IsSubscribed);
    }

    [Fact]
    public void WorkerWithoutConnection_IsNotSubscribed()
    {
        using var services = new ServiceCollection()
            .BuildServiceProvider();

        var options = Options.Create(
            new NotificationConsumerOptions
            {
                Enabled = true
            });

        using var worker = CreateWorker(services, options);

        Assert.False(worker.IsConnected);
        Assert.False(worker.IsSubscribed);
    }

    private static NotificationWorker CreateWorker(
        IServiceProvider services,
        IOptions<NotificationConsumerOptions> options)
    {
        return new NotificationWorker(
            Options.Create(new RabbitMqOptions()),
            options,
            services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<NotificationWorker>.Instance);
    }
}