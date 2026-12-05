namespace NotificationService.Messaging.Contracts;

public sealed class ReceivedMessage<T>
{
    public string MessageId { get; init; } = string.Empty;

    public required MessageEnvelope<T> Envelope { get; init; }
}