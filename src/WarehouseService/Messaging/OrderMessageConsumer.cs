using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json;
using WarehouseService.DTOs;
using WarehouseService.Validation;
using Microsoft.Extensions.DependencyInjection;
using WarehouseService.Services;
using WarehouseService.Models;


namespace WarehouseService.Messaging;

public class OrderMessageConsumer : BackgroundService
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<OrderMessageConsumer> _logger;
    private readonly OrderMessageValidator _validator;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ReservationResultMapper _mapper;
    private readonly ReservationResultPublisher _publisher;

    public OrderMessageConsumer(IOptions<RabbitMqOptions> options, ILogger<OrderMessageConsumer> logger, OrderMessageValidator validator, IServiceScopeFactory scopeFactory, ReservationResultMapper mapper, ReservationResultPublisher publisher)
    {
        _options = options.Value;
        _logger = logger;
        _validator = validator;
        _scopeFactory = scopeFactory;
        _mapper = mapper;
        _publisher = publisher;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Use external configuration to establish the broker connection.
        ConnectionFactory factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost
        };

        // Share a single connection across all consumer workers.
        await using IConnection connection = await factory.CreateConnectionAsync(stoppingToken);

        _logger.LogInformation("Warehouse Service connected to RabbitMQ.");

        // Initialize the shared topology before starting any workers.
        await using (IChannel channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken))
        {
            await InitializeTopologyAsync(channel, stoppingToken);
        }

        // Link worker cancellation to the application lifecycle.
        using CancellationTokenSource workerCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);

        // Keep track of all running worker tasks.
        List<Task> workerTasks = new List<Task>();

        // Start the configured number of supervised workers.
        for (int workerId = 1; workerId <= _options.WorkerCount; workerId++)
        {
            Task workerTask = RunSupervisedWorkerAsync(connection, workerId, workerCancellation);

            workerTasks.Add(workerTask);
        }

        _logger.LogInformation("Warehouse Service starting {WorkerCount} workers.", _options.WorkerCount);

        // Wait for all workers to complete before disposing the shared connection.
        await Task.WhenAll(workerTasks);

        // Start the configured number of independent workers.
        for (int workerId = 1; workerId <= _options.WorkerCount; workerId++)
        {
            Task workerTask = RunWorkerAsync(connection, workerId, stoppingToken);

            workerTasks.Add(workerTask);
        }

        _logger.LogInformation("Warehouse Service starting {WorkerCount} workers.", _options.WorkerCount);

        // Keep the background service alive while the workers are running.
        await Task.WhenAll(workerTasks);

        // Fail fast if the worker configuration is invalid.
        ValidateWorkerConfiguration();
    }

    private async Task InitializeTopologyAsync(IChannel channel, CancellationToken cancellationToken)
    {
        // Ensure the exchange exists when the service starts.
        await channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        // Ensure the queue survives broker restarts.
        await channel.QueueDeclareAsync(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        // Route relevant order messages to the shared Warehouse queue.
        await channel.QueueBindAsync(
            queue: _options.QueueName,
            exchange: _options.ExchangeName,
            routingKey: _options.RoutingKey,
            cancellationToken: cancellationToken);

        _logger.LogInformation("Warehouse messaging topology initialized.");
    }

    private async Task RunWorkerAsync(IConnection connection, int workerId, CancellationToken stoppingToken)
    {
        // Create a dedicated channel to isolate each worker's messaging operations.
        await using IChannel channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // Limit unacknowledged messages to distribute work across consumers.
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: _options.PrefetchCount, global: false, cancellationToken: stoppingToken);

        // Create an independent consumer for this worker.
        AsyncEventingBasicConsumer consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (sender, eventArgs) =>
        {
            _logger.LogInformation("Worker {WorkerId} received a message.", workerId);

            await HandleMessageAsync(channel, eventArgs);
        };

        // Store the consumer tag to cancel the subscription during shutdown.
        string consumerTag = await channel.BasicConsumeAsync(queue: _options.QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

        _logger.LogInformation("Warehouse worker {WorkerId} is listening for messages.", workerId);

        try
        {
            // Keep the worker alive until shutdown is requested.
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        finally
        {
            // Use a separate timeout because the stopping token is already cancelled.
            using CancellationTokenSource shutdownTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

            if (channel.IsOpen)
            {
                try
                {
                    // Stop the broker from delivering new messages to this consumer.
                    await channel.BasicCancelAsync(consumerTag, cancellationToken: shutdownTimeout.Token);

                    _logger.LogInformation("Warehouse worker {WorkerId} subscription cancelled.", workerId);
                }
                catch (Exception exception)
                {
                    // Channel disposal provides a fallback if consumer cancellation fails.
                    _logger.LogWarning(exception, "Could not cancel warehouse worker {WorkerId} cleanly.", workerId);
                }
            }
        }
    }

    private async Task HandleMessageAsync(IChannel channel, BasicDeliverEventArgs eventArgs)
    {
        string json = Encoding.UTF8.GetString(eventArgs.Body.Span);

        OrderMessageDto? message;

        try
        {
            // Convert the incoming JSON into our shared message contract.
            message = JsonSerializer.Deserialize<OrderMessageDto>(json);
        }
        catch (JsonException exception)
        {
            // Reject malformed messages because retrying will not fix their format.
            _logger.LogWarning(exception, "Order message could not be deserialized.");

            await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false);

            return;
        }

        // Validate the message before executing any business logic.
        List<string> errors = _validator.Validate(message);

        if (errors.Count > 0)
        {
            _logger.LogWarning("Order message validation failed: {Errors}", string.Join("; ", errors));

            await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false);

            return;
        }

        _logger.LogInformation("Order message successfully validated. OrderId: {OrderId}", message!.Envelope.Body.OrderId);

        try
        {
            // Create an isolated scope to avoid sharing database contexts between orders.
            await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();

            // Resolve the reservation service and its scoped dependencies.
            StockReservationService reservationService = scope.ServiceProvider.GetRequiredService<StockReservationService>();

            // Reserve stock and persist the result in a database transaction.
            StockReservation reservation = await reservationService.ReserveStockAsync(message, eventArgs.CancellationToken);

            _logger.LogInformation("Stock reservation completed. OrderId: {OrderId}, Status: {Status}", reservation.OrderId, reservation.Status);

            // Map the persisted reservation into the agreed result message contract.
            OrderMessageDto resultMessage = _mapper.MapReservationResult(message, reservation, _options.SenderId);

            // Publish the reservation result and wait for broker confirmation.
            await _publisher.PublishAsync(resultMessage, eventArgs.CancellationToken);
        }
        catch (OperationCanceledException) when (eventArgs.CancellationToken.IsCancellationRequested)
        {
            // Leave the message unacknowledged during cancellation.
            return;
        }
        catch (Exception exception)
        {
            // Log the failure without acknowledging an incomplete operation.
            _logger.LogError(exception, "Order processing failed. OrderId: {OrderId}", message.Envelope.Body.OrderId);

            // Delay redelivery to avoid an immediate retry loop.
            await Task.Delay(TimeSpan.FromSeconds(5), eventArgs.CancellationToken);

            // Allow RabbitMQ to redeliver the original order.
            await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: true);

            return;
        }

        // Acknowledge the original order only after successful publication.
        await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
    }

    private void ValidateWorkerConfiguration()
    {
        // Ensure that at least one consumer is available to process orders.
        if (_options.WorkerCount < 1)
        {
            throw new InvalidOperationException("WorkerCount must be greater than zero.");
        }

        // Prevent unlimited prefetch and uncontrolled message buffering.
        if (_options.PrefetchCount == 0)
        {
            throw new InvalidOperationException("PrefetchCount must be greater than zero.");
        }
    }

    private async Task RunSupervisedWorkerAsync(IConnection connection, int workerId, CancellationTokenSource workerCancellation)
    {
        try
        {
            // Run the worker using the shared cancellation token.
            await RunWorkerAsync(connection, workerId, workerCancellation.Token);
        }
        catch (OperationCanceledException) when (workerCancellation.IsCancellationRequested)
        {
            // Treat coordinated cancellation as an expected shutdown.
            _logger.LogInformation("Warehouse worker {WorkerId} stopped.", workerId);
        }
        catch (Exception exception)
        {
            // Report unexpected worker failures before stopping the remaining workers.
            _logger.LogError(exception, "Warehouse worker {WorkerId} failed.", workerId);

            await workerCancellation.CancelAsync();

            // Propagate the original failure to the background service.
            throw;
        }
    }


}