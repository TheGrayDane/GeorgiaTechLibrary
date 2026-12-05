using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace NotificationService.Messaging;

public sealed class RabbitMqConnectionService : BackgroundService
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqConnectionService> _logger;

    private volatile IConnection? _connection;

    public bool IsConnected =>
        _connection?.IsOpen == true;

    public async Task<IChannel> CreateChannelAsync(
        CancellationToken cancellationToken = default)
    {
        var connection = _connection;

        if (connection is null || !connection.IsOpen)
        {
            throw new InvalidOperationException(
                "RabbitMQ connection is not available.");
        }

        return await connection.CreateChannelAsync(
            cancellationToken: cancellationToken);
    }

    public RabbitMqConnectionService(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqConnectionService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.Username,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,

            AutomaticRecoveryEnabled = true,

            // The consumer manages topology and subscriptions.
            TopologyRecoveryEnabled = false,

            NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5),
            RequestedHeartbeat = TimeSpan.FromSeconds(10)
        };

        try
        {
            // Retry until the initial connection succeeds.
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _logger.LogInformation(
                        "Connecting to RabbitMQ at {HostName}:{Port}",
                        _options.HostName,
                        _options.Port);

                    _connection = await factory.CreateConnectionAsync(
                        "NotificationService",
                        stoppingToken);

                    _logger.LogInformation(
                        "RabbitMQ connection established");

                    break;
                }
                catch (Exception exception)
                    when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogWarning(
                        "RabbitMQ connection failed with {ErrorType}. Retrying in {RetrySeconds} seconds",
                        exception.GetType().Name,
                        5);

                    await Task.Delay(
                        TimeSpan.FromSeconds(5),
                        stoppingToken);
                }
            }

            // Monitor connection state.
            var wasConnected = IsConnected;

            while (!stoppingToken.IsCancellationRequested)
            {
                var isConnected = IsConnected;

                if (isConnected != wasConnected)
                {
                    if (isConnected)
                    {
                        _logger.LogInformation(
                            "RabbitMQ connection recovered");
                    }
                    else
                    {
                        _logger.LogWarning(
                            "RabbitMQ connection lost");
                    }

                    wasConnected = isConnected;
                }

                await Task.Delay(
                    TimeSpan.FromSeconds(1),
                    stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
        finally
        {
            var connection = _connection;
            _connection = null;

            if (connection is not null)
            {
                await connection.DisposeAsync();

                _logger.LogInformation(
                    "RabbitMQ connection disposed");
            }
        }
    }
}