using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using WarehouseService.DTOs;

namespace WarehouseService.Messaging;

public class ReservationResultPublisher
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<ReservationResultPublisher> _logger;

    public ReservationResultPublisher(IOptions<RabbitMqOptions> options, ILogger<ReservationResultPublisher> logger)
    {
        // Use the configured RabbitMQ settings instead of hardcoded values.
        _options = options.Value;

        // Enable structured logging of publishing operations and failures.
        _logger = logger;
    }
    public async Task PublishAsync(OrderMessageDto resultMessage, CancellationToken cancellationToken = default)
    {
        ConnectionFactory factory = CreateConnectionFactory();

        // Establish a separate connection for publishing reservation results.
        await using IConnection connection = await factory.CreateConnectionAsync(cancellationToken);

        // Enable publisher confirmations and automatic confirmation tracking.
        CreateChannelOptions channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        await using IChannel channel = await connection.CreateChannelAsync(channelOptions, cancellationToken);

        // Serialize the reservation result using the agreed JSON contract.
        string json = JsonSerializer.Serialize(resultMessage);

        // Convert the JSON message into UTF-8 bytes for RabbitMQ.
        byte[] body = Encoding.UTF8.GetBytes(json);

        // Configure message metadata and request persistent delivery.
        BasicProperties properties = new BasicProperties
        {
            ContentType = "application/json",
            ContentEncoding = "utf-8",
            Persistent = true,
            MessageId = resultMessage.MessageId.ToString()
        };

        // Publish the result and wait for confirmation from RabbitMQ.
        await channel.BasicPublishAsync(
            exchange: _options.ExchangeName,
            routingKey: _options.ResultRoutingKey,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        // Only log success after RabbitMQ has confirmed the publication.
        _logger.LogInformation("Reservation result {MessageId} published for order {OrderId}.", resultMessage.MessageId, resultMessage.Envelope.Body.OrderId);
    }

    private ConnectionFactory CreateConnectionFactory()
    {
        // Use the same RabbitMQ configuration as the order consumer.
        ConnectionFactory factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            VirtualHost = _options.VirtualHost,
            UserName = _options.UserName,
            Password = _options.Password
        };

        return factory;
    }

}