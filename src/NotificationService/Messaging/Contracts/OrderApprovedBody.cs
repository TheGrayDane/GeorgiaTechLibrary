namespace NotificationService.Messaging.Contracts;

public sealed class OrderApprovedBody
{
    public Guid OrderId { get; init; }

    public IReadOnlyCollection<OrderApprovedItem> Items { get; init; }
        = Array.Empty<OrderApprovedItem>();
}