namespace NotificationService.Models;

public sealed record ApprovedOrder(
    string MessageId,
    Guid OrderId,
    IReadOnlyCollection<Guid> SellerIds);

