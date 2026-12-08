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

        // Reuse the connection instead of creating one for every message.
        await using IConnection connection = await factory.CreateConnectionAsync(stoppingToken);

        // Create a logical communication channel within the connection.
        await using IChannel channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        _logger.LogInformation("Warehouse Service connected to RabbitMQ.");

        // Ensure the exchange exists when the service starts.
        await channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);

        // Ensure the queue survives broker restarts.
        await channel.QueueDeclareAsync(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        // Route relevant order messages to the Warehouse queue.
        await channel.QueueBindAsync(
            queue: _options.QueueName,
            exchange: _options.ExchangeName,
            routingKey: _options.RoutingKey,
            cancellationToken: stoppingToken);

        _logger.LogInformation("Warehouse messaging topology initialized.");

        // Receive messages asynchronously instead of polling the queue.
        AsyncEventingBasicConsumer consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (sender, eventArgs) =>
        {
            await HandleMessageAsync(channel, eventArgs);
        };

        // Subscribe to the queue and require manual acknowledgement.
        await channel.BasicConsumeAsync(queue: _options.QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

        _logger.LogInformation("Warehouse consumer is listening for messages.");

        // Keep the connection alive until the application shuts down.
        await Task.Delay(Timeout.Infinite, stoppingToken);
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


}