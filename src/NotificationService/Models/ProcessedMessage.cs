namespace NotificationService.Models;

public class ProcessedMessage
{
    public string MessageId { get; set; } = string.Empty;

    public DateTimeOffset ProcessedAt { get; set; }
        = DateTimeOffset.UtcNow;
}