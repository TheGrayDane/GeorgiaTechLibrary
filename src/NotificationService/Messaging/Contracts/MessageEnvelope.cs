namespace NotificationService.Messaging.Contracts;

public sealed class MessageEnvelope<T>
{
    public required MessageHeader Header { get; init; }

    public required T Body { get; init; }
}