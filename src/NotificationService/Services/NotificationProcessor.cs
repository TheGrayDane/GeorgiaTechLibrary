
using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Models;

namespace NotificationService.Services;

public sealed class NotificationProcessor
{
    private readonly NotificationDbContext _dbContext;
    private readonly ILogger<NotificationProcessor> _logger;

    public NotificationProcessor(
        NotificationDbContext dbContext,
        ILogger<NotificationProcessor> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task ProcessApprovedOrderAsync(
        ApprovedOrder order,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        // Validate incoming data.
        if (string.IsNullOrWhiteSpace(order.MessageId)
            || order.MessageId.Length > 255)
        {
            throw new ArgumentException(
                "Invalid MessageId.");
        }

        if (order.OrderId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid OrderId.");
        }

        if (order.SellerIds is null
            || order.SellerIds.Count == 0
            || order.SellerIds.Any(id => id == Guid.Empty))
        {
            throw new ArgumentException(
                "Invalid SellerIds.");
        }

        // One notification per unique seller.
        var sellerIds = order.SellerIds
            .Distinct()
            .OrderBy(id => id)
            .ToArray();

        var now = DateTimeOffset.UtcNow;

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        // Register the message atomically.
        var registered =
            await _dbContext.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO "ProcessedMessages"
                    ("MessageId", "ProcessedAt")
                VALUES
                    ({order.MessageId}, {now})
                ON CONFLICT ("MessageId") DO NOTHING
                """,
                cancellationToken);

        if (registered == 0)
        {
            await transaction.RollbackAsync(cancellationToken);

            _logger.LogInformation(
                "Duplicate message {MessageId} ignored for order {OrderId}",
                order.MessageId,
                order.OrderId);

            return;
        }

        var createdCount = 0;

        foreach (var sellerId in sellerIds)
        {
            var notificationId = Guid.NewGuid();

            var message =
                $"Payment approved for order {order.OrderId}. Please ship the purchased books.";

            var status = NotificationStatus.Pending.ToString();

            createdCount +=
                await _dbContext.Database.ExecuteSqlAsync(
                    $"""
                    INSERT INTO "Notifications"
                        ("Id", "OrderId", "SellerId",
                         "Message", "Status", "CreatedAt")
                    VALUES
                        ({notificationId}, {order.OrderId},
                         {sellerId}, {message}, {status}, {now})
                    ON CONFLICT ("OrderId", "SellerId") DO NOTHING
                    """,
                    cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Processed approved order {OrderId}. MessageId: {MessageId}. Sellers: {SellerCount}. Notifications created: {NotificationCount}",
            order.OrderId,
            order.MessageId,
            sellerIds.Length,
            createdCount);
    }
}
