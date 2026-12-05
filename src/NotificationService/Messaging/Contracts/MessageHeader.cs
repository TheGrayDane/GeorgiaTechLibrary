namespace NotificationService.Messaging.Contracts;

public sealed class MessageHeader
{
    public DateTimeOffset Timestamp { get; init; }

    public Guid SenderId { get; init; }

    public string SenderType { get; init; } = string.Empty;

    public string MessageType { get; init; } = string.Empty;

    public string Version { get; init; } = string.Empty;
}