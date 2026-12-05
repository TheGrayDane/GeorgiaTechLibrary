namespace NotificationService.Messaging;

public sealed class NotificationConsumerOptions
{
    public const string SectionName = "NotificationConsumer";

    public bool Enabled { get; set; } = false;

    public string ExchangeName { get; set; } =
        "notification.dev.events";

    public string QueueName { get; set; } =
        "notification.dev.orders";

    public string RoutingKey { get; set; } =
        "order.approved";

    public string DeadLetterExchangeName { get; set; } =
        "notification.dev.dlx";

    public string DeadLetterQueueName { get; set; } =
        "notification.dev.failed";

    public string DeadLetterRoutingKey { get; set; } =
        "notification.failed";

    public ushort PrefetchCount { get; set; } = 10;

    public int MaxProcessingAttempts { get; set; } = 3;

    public int RetryDelaySeconds { get; set; } = 5;
}