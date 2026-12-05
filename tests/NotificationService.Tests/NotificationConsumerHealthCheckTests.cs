using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NotificationService.Extensions;
using NotificationService.Messaging;
using NotificationService.Messaging.Consumers;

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

        using var connectionService = CreateConnectionService();

        using var consumer = CreateConsumer(
            services,
            connectionService,
            options);

        var healthCheck = new NotificationConsumerHealthCheck(
            consumer,
            options);

        var result = await healthCheck.CheckHealthAsync(
            new HealthCheckContext());

        Assert.Equal(HealthStatus.Healthy, result.Status);

        Assert.Equal(
            "Notification consumer is disabled by configuration.",
            result.Description);

        Assert.False(consumer.IsSubscribed);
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

        using var connectionService = CreateConnectionService();

        using var consumer = CreateConsumer(
            services,
            connectionService,
            options);

        var healthCheck = new NotificationConsumerHealthCheck(
            consumer,
            options);

        var result = await healthCheck.CheckHealthAsync(
            new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);

        Assert.Equal(
            "Notification consumer subscription is unavailable.",
            result.Description);

        Assert.False(consumer.IsSubscribed);
    }

    [Fact]
    public void ConsumerWithoutConnection_IsNotSubscribed()
    {
        using var services = new ServiceCollection()
            .BuildServiceProvider();

        var options = Options.Create(
            new NotificationConsumerOptions
            {
                Enabled = true
            });

        using var connectionService = CreateConnectionService();

        using var consumer = CreateConsumer(
            services,
            connectionService,
            options);

        Assert.False(connectionService.IsConnected);
        Assert.False(consumer.IsSubscribed);
    }

    private static RabbitMqConnectionService CreateConnectionService()
    {
        return new RabbitMqConnectionService(
            Options.Create(new RabbitMqOptions()),
            NullLogger<RabbitMqConnectionService>.Instance);
    }

    private static NotificationConsumer CreateConsumer(
        IServiceProvider services,
        RabbitMqConnectionService connectionService,
        IOptions<NotificationConsumerOptions> options)
    {
        var topology = new RabbitMqTopology(
            options,
            NullLogger<RabbitMqTopology>.Instance);

        return new NotificationConsumer(
            connectionService,
            topology,
            services.GetRequiredService<IServiceScopeFactory>(),
            options,
            NullLogger<NotificationConsumer>.Instance);
    }
}