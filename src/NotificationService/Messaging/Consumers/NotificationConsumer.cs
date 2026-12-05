using System.Text.Json;
using Microsoft.Extensions.Options;
using NotificationService.Models;
using NotificationService.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationService.Messaging.Consumers;

public sealed class NotificationConsumer : BackgroundService
{
    private readonly RabbitMqConnectionService _connectionService;
    private readonly RabbitMqTopology _topology;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NotificationConsumerOptions _options;
    private readonly ILogger<NotificationConsumer> _logger;

    private IChannel? _subscribedChannel;

    public bool IsSubscribed =>
        _connectionService.IsConnected &&
        Volatile.Read(ref _subscribedChannel)?.IsOpen == true;

    public NotificationConsumer(
        RabbitMqConnectionService connectionService,
        RabbitMqTopology topology,
        IServiceScopeFactory scopeFactory,
        IOptions<NotificationConsumerOptions> options,
        ILogger<NotificationConsumer> logger)
    {
        _connectionService = connectionService;
        _topology = topology;
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation(
                "Notification consumer is disabled.");

            return;
        }

        _logger.LogInformation(
            "Notification consumer is starting.");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (!_connectionService.IsConnected)
                    {
                        await Task.Delay(
                            TimeSpan.FromSeconds(2),
                            stoppingToken);

                        continue;
                    }

                    await ConsumeAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                    when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(
                        "Notification consumer failed with {ErrorType}. Restarting consumer session.",
                        exception.GetType().Name);
                }

                await Task.Delay(
                    TimeSpan.FromSeconds(5),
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
            Volatile.Write(ref _subscribedChannel, null);

            _logger.LogInformation(
                "Notification consumer stopped.");
        }
    }

    private async Task ConsumeAsync(
        CancellationToken stoppingToken)
    {
        // Keep the cancellation source alive until the
        // channel and its consumer have been disposed.
        using var sessionCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                stoppingToken);

        var sessionToken = sessionCancellation.Token;

        await using var channel =
            await _connectionService.CreateChannelAsync(
                sessionToken);

        await _topology.DeclareAsync(
            channel,
            sessionToken);

        var consumer =
            new AsyncEventingBasicConsumer(channel);

        var sessionLock = new object();
        var sessionEnded = false;

        void EndSession()
        {
            lock (sessionLock)
            {
                if (sessionEnded)
                {
                    return;
                }

                sessionEnded = true;

                // Only clear the channel owned by this session.
                Interlocked.CompareExchange(
                    ref _subscribedChannel,
                    null,
                    channel);

                sessionCancellation.Cancel();
            }
        }

        channel.ChannelShutdownAsync += (_, _) =>
        {
            EndSession();

            return Task.CompletedTask;
        };

        consumer.UnregisteredAsync += (_, _) =>
        {
            EndSession();

            return Task.CompletedTask;
        };

        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                await HandleDeliveryAsync(
                    channel,
                    delivery,
                    sessionToken);
            }
            catch (OperationCanceledException)
                when (sessionToken.IsCancellationRequested)
            {
                // Leave the message unacknowledged.
                // RabbitMQ can redeliver it later.
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    "Delivery handling failed with {ErrorType}. DeliveryTag: {DeliveryTag}. Restarting consumer session.",
                    exception.GetType().Name,
                    delivery.DeliveryTag);

                EndSession();
            }
        };

        try
        {
            var consumerTag =
                await channel.BasicConsumeAsync(
                    queue: _options.QueueName,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: sessionToken);

            // Synchronize subscription registration with
            // shutdown and cancellation callbacks.
            lock (sessionLock)
            {
                if (sessionEnded ||
                    sessionToken.IsCancellationRequested ||
                    !channel.IsOpen)
                {
                    return;
                }

                Volatile.Write(
                    ref _subscribedChannel,
                    channel);
            }

            _logger.LogInformation(
                "Notification consumer subscribed to {QueueName}. ConsumerTag: {ConsumerTag}",
                _options.QueueName,
                consumerTag);

            while (channel.IsOpen &&
                   !sessionToken.IsCancellationRequested)
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(1),
                    sessionToken);
            }
        }
        catch (OperationCanceledException)
            when (sessionToken.IsCancellationRequested)
        {
            // Expected during shutdown or session recovery.
        }
        finally
        {
            EndSession();

            _logger.LogInformation(
                "Notification consumer session ended. Queue: {QueueName}",
                _options.QueueName);
        }
    }

    private async Task HandleDeliveryAsync(
        IChannel channel,
        BasicDeliverEventArgs delivery,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ApprovedOrder order;

        try
        {
            // Deserialize while the delivery body is available.
            order =
                OrderApprovedMessageDeserializer.Deserialize(
                    delivery.Body,
                    delivery.BasicProperties.MessageId);
        }
        catch (Exception exception)
            when (exception is JsonException or ArgumentException)
        {
            _logger.LogWarning(
                "Invalid notification message rejected. ErrorType: {ErrorType}. DeliveryTag: {DeliveryTag}",
                exception.GetType().Name,
                delivery.DeliveryTag);

            await channel.BasicNackAsync(
                deliveryTag: delivery.DeliveryTag,
                multiple: false,
                requeue: false,
                cancellationToken: cancellationToken);

            return;
        }

        _logger.LogInformation(
            "Received approved order {OrderId}. MessageId: {MessageId}. Redelivered: {Redelivered}",
            order.OrderId,
            order.MessageId,
            delivery.Redelivered);

        var processed = await ProcessWithRetryAsync(
            order,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        if (processed)
        {
            // Acknowledge only after successful processing.
            await channel.BasicAckAsync(
                deliveryTag: delivery.DeliveryTag,
                multiple: false,
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Message acknowledged. MessageId: {MessageId}, OrderId: {OrderId}",
                order.MessageId,
                order.OrderId);
        }
        else
        {
            // Route the failed message to the dead letter queue.
            await channel.BasicNackAsync(
                deliveryTag: delivery.DeliveryTag,
                multiple: false,
                requeue: false,
                cancellationToken: cancellationToken);

            _logger.LogError(
                "Message rejected after processing failure. MessageId: {MessageId}, OrderId: {OrderId}",
                order.MessageId,
                order.OrderId);
        }
    }

    private async Task<bool> ProcessWithRetryAsync(
        ApprovedOrder order,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1;
             attempt <= _options.MaxProcessingAttempts;
             attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                // Create a fresh scope and DbContext for each attempt.
                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var processor = scope.ServiceProvider
                    .GetRequiredService<NotificationProcessor>();

                await processor.ProcessApprovedOrderAsync(
                    order,
                    cancellationToken);

                return true;
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
                when (TransientProcessingErrorDetector
                    .IsTransient(exception))
            {
                cancellationToken.ThrowIfCancellationRequested();

                _logger.LogWarning(
                    "Transient processing failure. MessageId: {MessageId}, OrderId: {OrderId}, Attempt: {Attempt}/{MaxAttempts}, ErrorType: {ErrorType}",
                    order.MessageId,
                    order.OrderId,
                    attempt,
                    _options.MaxProcessingAttempts,
                    exception.GetType().Name);

                if (attempt == _options.MaxProcessingAttempts)
                {
                    return false;
                }

                await Task.Delay(
                    TimeSpan.FromSeconds(
                        _options.RetryDelaySeconds),
                    cancellationToken);
            }
            catch (Exception exception)
            {
                cancellationToken.ThrowIfCancellationRequested();

                _logger.LogError(
                    "Non-retryable processing failure. MessageId: {MessageId}, OrderId: {OrderId}, ErrorType: {ErrorType}",
                    order.MessageId,
                    order.OrderId,
                    exception.GetType().Name);

                return false;
            }
        }

        return false;
    }
}