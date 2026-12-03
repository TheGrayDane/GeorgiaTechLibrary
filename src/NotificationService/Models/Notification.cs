namespace NotificationService.Models;

public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrderId { get; set; }

    public Guid SellerId { get; set; }

    public string Message { get; set; } = string.Empty;

    public NotificationStatus Status { get; set; }
        = NotificationStatus.Pending;

    public DateTimeOffset CreatedAt { get; set; }
        = DateTimeOffset.UtcNow;

    public DateTimeOffset? SentAt { get; set; }
}