using System.Text.Json;
using Microsoft.Extensions.Options;
using NotificationService.Messaging;
using NotificationService.Models;
using NotificationService.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using NotificationService.Validation;
namespace NotificationService.Workers;

public sealed class NotificationWorker : BackgroundService
{
    private readonly RabbitMqOptions _rabbitMq;
    private readonly NotificationConsumerOptions _options;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationWorker> _logger;

    private volatile IConnection? _connection;
    private volatile IChannel? _subscribedChannel;

    public bool IsConnected =>
        _connection?.IsOpen == true;

    public bool IsSubscribed =>
        IsConnected && _subscribedChannel?.IsOpen == true;

    public NotificationWorker(
        IOptions<RabbitMqOptions> rabbitMq,
        IOptions<NotificationConsumerOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationWorker> logger)
    {
        _rabbitMq = rabbitMq.Value;
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _rabbitMq.HostName,
            Port = _rabbitMq.Port,
            UserName = _rabbitMq.Username,
            Password = _rabbitMq.Password,
            VirtualHost = _rabbitMq.VirtualHost,
            AutomaticRecoveryEnabled = false,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5),
            RequestedHeartbeat = TimeSpan.FromSeconds(10)
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunSessionAsync(factory, stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
                when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    "RabbitMQ session failed: {ErrorType}. Retrying.",
                    exception.GetType().Name);
            }
            finally
            {
                _subscribedChannel = null;
                _connection = null;
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(5),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task RunSessionAsync(
        ConnectionFactory factory,
        CancellationToken stoppingToken)
    {
        await using var connection =
            await factory.CreateConnectionAsync(
                "NotificationService",
                stoppingToken);

        _connection = connection;

        _logger.LogInformation("Connected to RabbitMQ");

        if (!_options.Enabled)
        {
            while (connection.IsOpen)
            {
                await Task.Delay(1000, stoppingToken);
            }

            return;
        }

        using var session =
            CancellationTokenSource.CreateLinkedTokenSource(
                stoppingToken);

        var token = session.Token;

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: token);

        await DeclareTopologyAsync(channel, token);

        var consumer = new AsyncEventingBasicConsumer(channel);

        channel.ChannelShutdownAsync += (_, _) =>
        {
            _subscribedChannel = null;
            session.Cancel();
            return Task.CompletedTask;
        };

        consumer.UnregisteredAsync += (_, _) =>
        {
            _subscribedChannel = null;
            session.Cancel();
            return Task.CompletedTask;
        };

        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                await HandleMessageAsync(channel, delivery, token);
            }
            catch (OperationCanceledException)
                when (token.IsCancellationRequested)
            {
                // Unacknowledged messages can be redelivered.
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    "Message handling failed: {ErrorType}",
                    exception.GetType().Name);

                _subscribedChannel = null;
                session.Cancel();
            }
        };

        try
        {
            await channel.BasicConsumeAsync(
                queue: _options.QueueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: token);

            _subscribedChannel = channel;

            _logger.LogInformation(
                "Listening on {QueueName}",
                _options.QueueName);

            while (channel.IsOpen && !token.IsCancellationRequested)
            {
                await Task.Delay(1000, token);
            }
        }
        catch (OperationCanceledException)
            when (token.IsCancellationRequested)
        {
            // Expected during shutdown or connection recovery.
        }
        finally
        {
            _subscribedChannel = null;
            session.Cancel();
        }
    }

    private async Task DeclareTopologyAsync(
        IChannel channel,
        CancellationToken token)
    {
        await channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            cancellationToken: token);

        await channel.ExchangeDeclareAsync(
            exchange: _options.DeadLetterExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            cancellationToken: token);

        await channel.QueueDeclareAsync(
            queue: _options.DeadLetterQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: token);

        await channel.QueueBindAsync(
            queue: _options.DeadLetterQueueName,
            exchange: _options.DeadLetterExchangeName,
            routingKey: _options.DeadLetterRoutingKey,
            cancellationToken: token);

        await channel.QueueDeclareAsync(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] =
                    _options.DeadLetterExchangeName,

                ["x-dead-letter-routing-key"] =
                    _options.DeadLetterRoutingKey
            },
            cancellationToken: token);

        await channel.QueueBindAsync(
            queue: _options.QueueName,
            exchange: _options.ExchangeName,
            routingKey: _options.RoutingKey,
            cancellationToken: token);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: _options.PrefetchCount,
            global: false,
            cancellationToken: token);
    }

    private async Task HandleMessageAsync(
        IChannel channel,
        BasicDeliverEventArgs delivery,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        ApprovedOrder order;

        try
        {
order = OrderMessageValidator.Deserialize(
    delivery.Body,
    delivery.BasicProperties.MessageId);
        }
        catch (Exception exception)
            when (exception is JsonException or ArgumentException)
        {
            _logger.LogWarning(
                "Invalid notification message: {ErrorType}",
                exception.GetType().Name);

            await channel.BasicNackAsync(
                delivery.DeliveryTag,
                multiple: false,
                requeue: false,
                cancellationToken: token);

            return;
        }

        var correlationId =
            string.IsNullOrWhiteSpace(delivery.BasicProperties.CorrelationId)
                ? order.OrderId.ToString()
                : delivery.BasicProperties.CorrelationId;

        using var scope = _logger.BeginScope(
            new Dictionary<string, object>
            {
                ["CorrelationId"] = correlationId,
                ["OrderId"] = order.OrderId,
                ["MessageId"] = order.MessageId
            });

        _logger.LogInformation("Processing approved order");

        var processed = await ProcessWithRetryAsync(order, token);

        token.ThrowIfCancellationRequested();

        if (processed)
        {
            await channel.BasicAckAsync(
                delivery.DeliveryTag,
                multiple: false,
                cancellationToken: token);

            _logger.LogInformation(
                "Message {MessageId} acknowledged",
                order.MessageId);
        }
        else
        {
            await channel.BasicNackAsync(
                delivery.DeliveryTag,
                multiple: false,
                requeue: false,
                cancellationToken: token);

            _logger.LogError(
                "Message {MessageId} rejected",
                order.MessageId);
        }
    }

    private async Task<bool> ProcessWithRetryAsync(
        ApprovedOrder order,
        CancellationToken token)
    {
        for (var attempt = 1;
             attempt <= _options.MaxProcessingAttempts;
             attempt++)
        {
            token.ThrowIfCancellationRequested();

            try
            {
                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var processor = scope.ServiceProvider
                    .GetRequiredService<NotificationProcessor>();

                await processor.ProcessApprovedOrderAsync(
                    order, token);

                return true;
            }
            catch (OperationCanceledException)
                when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                token.ThrowIfCancellationRequested();

                if (!TransientProcessingErrorDetector
                        .IsTransient(exception)
                    || attempt == _options.MaxProcessingAttempts)
                {
                    _logger.LogError(
                        "Processing failed for {MessageId}: {ErrorType}",
                        order.MessageId,
                        exception.GetType().Name);

                    return false;
                }

                _logger.LogWarning(
                    "Retrying message {MessageId}. Attempt {Attempt}",
                    order.MessageId,
                    attempt);

                await Task.Delay(
                    TimeSpan.FromSeconds(_options.RetryDelaySeconds),
                    token);
            }
        }

        return false;
    }
}