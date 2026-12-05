
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace NotificationService.Messaging;

public sealed class RabbitMqTopology
{
    private readonly NotificationConsumerOptions _options;
    private readonly ILogger<RabbitMqTopology> _logger;

    public RabbitMqTopology(
        IOptions<NotificationConsumerOptions> options,
        ILogger<RabbitMqTopology> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task DeclareAsync(
        IChannel channel,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(channel);

        // Declare the main exchange.
        await channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Declare the dead letter exchange.
        await channel.ExchangeDeclareAsync(
            exchange: _options.DeadLetterExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Declare the dead letter queue.
        await channel.QueueDeclareAsync(
            queue: _options.DeadLetterQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Bind the dead letter queue to its exchange.
        await channel.QueueBindAsync(
            queue: _options.DeadLetterQueueName,
            exchange: _options.DeadLetterExchangeName,
            routingKey: _options.DeadLetterRoutingKey,
            cancellationToken: cancellationToken);

        // Configure dead lettering for the main queue.
        var queueArguments = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] =
                _options.DeadLetterExchangeName,

            ["x-dead-letter-routing-key"] =
                _options.DeadLetterRoutingKey
        };

        // Declare the main notification queue.
        await channel.QueueDeclareAsync(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: queueArguments,
            cancellationToken: cancellationToken);

        // Bind the main queue to the main exchange.
        await channel.QueueBindAsync(
            queue: _options.QueueName,
            exchange: _options.ExchangeName,
            routingKey: _options.RoutingKey,
            cancellationToken: cancellationToken);

        // Configure consumer prefetch.
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: _options.PrefetchCount,
            global: false,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "RabbitMQ topology declared. Exchange: {ExchangeName}, Queue: {QueueName}, RoutingKey: {RoutingKey}, DeadLetterExchange: {DeadLetterExchangeName}, DeadLetterQueue: {DeadLetterQueueName}, PrefetchCount: {PrefetchCount}",
            _options.ExchangeName,
            _options.QueueName,
            _options.RoutingKey,
            _options.DeadLetterExchangeName,
            _options.DeadLetterQueueName,
            _options.PrefetchCount);
    }
}
