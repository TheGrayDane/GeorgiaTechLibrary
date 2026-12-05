namespace NotificationService.Messaging.Contracts;

public sealed class OrderApprovedItem
{
    public Guid ProductId { get; init; }

    public Guid SellerId { get; init; }

    public int Quantity { get; init; }
}