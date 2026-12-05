using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using NotificationService.Data;
using NotificationService.Extensions;
using NotificationService.Middleware;
using NotificationService.Services;
using NotificationService.Messaging;
using NotificationService.Workers;

var builder = WebApplication.CreateBuilder(args);

// Structured logging
builder.Logging.ClearProviders();

builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    options.UseUtcTimestamp = true;
});

// Database
var connectionString =
    builder.Configuration.GetConnectionString("NotificationDb")
    ?? throw new InvalidOperationException(
        "Connection string 'NotificationDb' is missing.");

builder.Services.AddDbContext<NotificationDbContext>(options =>
    options.UseNpgsql(connectionString));

// RabbitMQ configuration
builder.Services.AddOptions<RabbitMqOptions>()
    .Bind(builder.Configuration.GetSection(
        RabbitMqOptions.SectionName))
    .Validate(options =>
        !string.IsNullOrWhiteSpace(options.HostName)
        && options.Port is > 0 and <= 65535
        && !string.IsNullOrWhiteSpace(options.Username)
        && !string.IsNullOrWhiteSpace(options.Password),
        "Invalid RabbitMQ configuration.")
    .ValidateOnStart();

// Notification consumer configuration
builder.Services.AddOptions<NotificationConsumerOptions>()
    .Bind(builder.Configuration.GetSection(
        NotificationConsumerOptions.SectionName))
    .Validate(options =>
        !string.IsNullOrWhiteSpace(options.ExchangeName)
        && !string.IsNullOrWhiteSpace(options.QueueName)
        && !string.IsNullOrWhiteSpace(options.RoutingKey)
        && !string.IsNullOrWhiteSpace(options.DeadLetterExchangeName)
        && !string.IsNullOrWhiteSpace(options.DeadLetterQueueName)
        && !string.IsNullOrWhiteSpace(options.DeadLetterRoutingKey)
        && options.ExchangeName != options.DeadLetterExchangeName
        && options.QueueName != options.DeadLetterQueueName
        && options.PrefetchCount > 0
        && options.MaxProcessingAttempts is >= 1 and <= 10
        && options.RetryDelaySeconds is >= 1 and <= 60,
        "Invalid notification consumer configuration.")
    .ValidateOnStart();

// Notification processing
builder.Services.AddScoped<NotificationProcessor>();

builder.Services.AddSingleton<NotificationWorker>();

builder.Services.AddHostedService<NotificationWorker>(services =>
    services.GetRequiredService<NotificationWorker>());

// Health checks
builder.Services.AddHealthChecks()
    .AddCheck<NotificationDatabaseHealthCheck>(
        "notificationdb",
        tags: new[] { "ready" },
        timeout: TimeSpan.FromSeconds(5))
    .AddCheck<RabbitMqHealthCheck>(
        "rabbitmq",
        tags: new[] { "ready" },
        timeout: TimeSpan.FromSeconds(5))
    .AddCheck<NotificationConsumerHealthCheck>(
        "notificationconsumer",
        tags: new[] { "ready" },
        timeout: TimeSpan.FromSeconds(5));

builder.Services.AddControllers();

var app = builder.Build();

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();