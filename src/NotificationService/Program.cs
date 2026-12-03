using NotificationService.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using NotificationService.Data;
using NotificationService.Extensions;
using NotificationService.Middleware;
using NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure structured logging
builder.Logging.ClearProviders();

builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    options.UseUtcTimestamp = true;
});

// Register database connection
var connectionString =
    builder.Configuration.GetConnectionString("NotificationDb")
    ?? throw new InvalidOperationException(
        "Connection string 'NotificationDb' is missing.");

builder.Services.AddDbContext<NotificationDbContext>(options =>
    options.UseNpgsql(connectionString));

// Register health checks
builder.Services.AddHealthChecks()
    .AddCheck<NotificationDatabaseHealthCheck>(
        name: "notificationdb",
        tags: new[] { "ready" },
        timeout: TimeSpan.FromSeconds(5))
    .AddCheck<RabbitMqHealthCheck>(
        name: "rabbitmq",
        tags: new[] { "ready" },
        timeout: TimeSpan.FromSeconds(5));

// Register controllers
builder.Services.AddControllers();
// Register RabbitMQ configuration
builder.Services.AddOptions<RabbitMqOptions>()
    .Bind(builder.Configuration.GetSection(
        RabbitMqOptions.SectionName))
    .Validate(options =>
        !string.IsNullOrWhiteSpace(options.HostName),
        "RabbitMQ HostName is required.")
    .Validate(options =>
        options.Port is > 0 and <= 65535,
        "RabbitMQ Port is invalid.")
    .Validate(options =>
        !string.IsNullOrWhiteSpace(options.Username),
        "RabbitMQ Username is required.")
    .Validate(options =>
        !string.IsNullOrWhiteSpace(options.Password),
        "RabbitMQ Password is required.")
   .ValidateOnStart();

// Register RabbitMQ connection management
builder.Services.AddSingleton<RabbitMqConnectionService>();

builder.Services.AddHostedService<RabbitMqConnectionService>(
    services => services
        .GetRequiredService<RabbitMqConnectionService>());

// Register notification processing
builder.Services.AddScoped<NotificationProcessor>();

var app = builder.Build();

// Register request logging middleware
app.UseMiddleware<RequestLoggingMiddleware>();

// Configure the HTTP request pipeline
app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// Map health check endpoints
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
