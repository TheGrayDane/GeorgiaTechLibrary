namespace WarehouseService.Messaging;

public class RabbitMqOptions
{
    // Define the connection settings for the RabbitMQ broker.
    public string HostName { get; set; } = string.Empty;
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string VirtualHost { get; set; } = "/";

    // Keep messaging topology configurable across environments.
    public string ExchangeName { get; set; } = string.Empty;
    public string QueueName { get; set; } = string.Empty;
    public string RoutingKey { get; set; } = string.Empty;

    // Routing key used when publishing completed reservation results.
    public string ResultRoutingKey { get; set; } = string.Empty;

    // Stable identity of the Warehouse Service.
    public Guid SenderId { get; set; }

    // Configure the number of consumers processing orders concurrently.
    public int WorkerCount { get; set; } = 4;

    // Limit the number of unacknowledged messages per consumer.
    public ushort PrefetchCount { get; set; } = 1;

}