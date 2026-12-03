using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;

namespace GeorgiaTechLibrary.Extensions;

public static class HealthCheckExtensions
{
    public static IServiceCollection AddApplicationHealthChecks(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var healthChecks = services.AddHealthChecks();

        // PostgreSQL configuration
        var postgresConnectionString =
            configuration.GetConnectionString("PostgreSQL");

        if (!string.IsNullOrWhiteSpace(postgresConnectionString))
        {
            healthChecks.AddNpgSql(
                postgresConnectionString,
                name: "postgresql",
                tags: new[] { "ready" },
                timeout: TimeSpan.FromSeconds(5));
        }
        else
        {
            healthChecks.AddCheck(
                "postgresql",
                () => HealthCheckResult.Unhealthy(
                    "PostgreSQL configuration is missing."),
                tags: new[] { "ready" });
        }

        // RabbitMQ configuration
        var rabbitUsername = configuration["RabbitMQ:Username"];
        var rabbitPassword = configuration["RabbitMQ:Password"];

        if (!string.IsNullOrWhiteSpace(rabbitUsername) &&
            !string.IsNullOrWhiteSpace(rabbitPassword))
        {
            services.AddSingleton<IConnection>(_ =>
            {
                var factory = new ConnectionFactory
                {
                    HostName = configuration["RabbitMQ:HostName"]
                        ?? "localhost",
                    UserName = rabbitUsername,
                    Password = rabbitPassword,
                    Port = 5672,
                    AutomaticRecoveryEnabled = true
                };

                return factory.CreateConnectionAsync()
                    .GetAwaiter()
                    .GetResult();
            });

            healthChecks.AddRabbitMQ(
                name: "rabbitmq",
                tags: new[] { "ready" },
                timeout: TimeSpan.FromSeconds(5));
        }
        else
        {
            healthChecks.AddCheck(
                "rabbitmq",
                () => HealthCheckResult.Unhealthy(
                    "RabbitMQ configuration is missing."),
                tags: new[] { "ready" });
        }

        return services;
    }

    public static WebApplication MapApplicationHealthChecks(
        this WebApplication app)
    {
        // General Health Check
        app.MapHealthChecks("/health");

        // Liveness Health Check
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false
        });

        // Readiness Health Check
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready")
        });

        return app;
    }
}