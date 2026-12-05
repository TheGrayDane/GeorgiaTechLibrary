
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NotificationService.Data;
using NotificationService.Models;
using NotificationService.Services;
using Npgsql;

namespace NotificationService.Tests;

[Collection(NotificationDatabaseCollection.Name)]
public sealed class NotificationProcessorTests
{
    private static NotificationProcessor CreateProcessor(
        NotificationDbContext dbContext)
    {
        return new NotificationProcessor(
            dbContext,
            NullLogger<NotificationProcessor>.Instance);
    }

    private static string NewMessageId()
        => Guid.NewGuid().ToString();

    // NP01
    [Fact]
    public async Task ApprovedOrder_WithOneSeller_CreatesOneNotification()
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);

        var orderId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();
        var messageId = NewMessageId();

        await processor.ProcessApprovedOrderAsync(
            new ApprovedOrder(
                messageId,
                orderId,
                new[] { sellerId }));

        var notification = await db.Notifications
            .SingleAsync(n => n.OrderId == orderId);

        Assert.Equal(sellerId, notification.SellerId);

        Assert.Equal(
            NotificationStatus.Pending,
            notification.Status);

        Assert.Null(notification.SentAt);

        Assert.False(
            string.IsNullOrWhiteSpace(notification.Message));

        Assert.True(await db.ProcessedMessages
            .AnyAsync(m => m.MessageId == messageId));
    }

    // NP02
    [Fact]
    public async Task ApprovedOrder_WithMultipleSellers_CreatesOnePerSeller()
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);

        var orderId = Guid.NewGuid();

        var sellers = new[]
        {
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid()
        };

        await processor.ProcessApprovedOrderAsync(
            new ApprovedOrder(
                NewMessageId(),
                orderId,
                sellers));

        var notifications = await db.Notifications
            .Where(n => n.OrderId == orderId)
            .ToListAsync();

        Assert.Equal(3, notifications.Count);

        Assert.Equal(
            sellers.OrderBy(id => id).ToArray(),
            notifications
                .Select(n => n.SellerId)
                .OrderBy(id => id)
                .ToArray());
    }

    // NP03
    [Fact]
    public async Task ApprovedOrder_WithRepeatedSellerIds_CreatesNoDuplicates()
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);

        var orderId = Guid.NewGuid();

        var sellerA = Guid.NewGuid();
        var sellerB = Guid.NewGuid();

        await processor.ProcessApprovedOrderAsync(
            new ApprovedOrder(
                NewMessageId(),
                orderId,
                new[]
                {
                    sellerA,
                    sellerA,
                    sellerB,
                    sellerB,
                    sellerA
                }));

        var notifications = await db.Notifications
            .Where(n => n.OrderId == orderId)
            .ToListAsync();

        Assert.Equal(2, notifications.Count);

        Assert.Contains(
            notifications,
            n => n.SellerId == sellerA);

        Assert.Contains(
            notifications,
            n => n.SellerId == sellerB);
    }

    // NP04
    [Fact]
    public async Task ApprovedOrder_WithRepeatedMessageId_IsIgnored()
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);

        var order = new ApprovedOrder(
            NewMessageId(),
            Guid.NewGuid(),
            new[] { Guid.NewGuid() });

        await processor.ProcessApprovedOrderAsync(order);

        var originalNotification = await db.Notifications
            .AsNoTracking()
            .SingleAsync(n => n.OrderId == order.OrderId);

        await processor.ProcessApprovedOrderAsync(order);

        var notification = await db.Notifications
            .AsNoTracking()
            .SingleAsync(n => n.OrderId == order.OrderId);

        Assert.Equal(
            originalNotification.Id,
            notification.Id);

        Assert.Equal(
            originalNotification.CreatedAt,
            notification.CreatedAt);

        Assert.Equal(1, await db.ProcessedMessages
            .CountAsync(m => m.MessageId == order.MessageId));
    }

    // NP05
    [Fact]
    public async Task ApprovedOrder_WithDifferentMessageIds_CreatesNoDuplicates()
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);

        var orderId = Guid.NewGuid();
        var sellerId = Guid.NewGuid();

        var messageA = NewMessageId();
        var messageB = NewMessageId();

        await processor.ProcessApprovedOrderAsync(
            new ApprovedOrder(
                messageA,
                orderId,
                new[] { sellerId }));

        await processor.ProcessApprovedOrderAsync(
            new ApprovedOrder(
                messageB,
                orderId,
                new[] { sellerId }));

        Assert.Equal(1, await db.Notifications
            .CountAsync(n => n.OrderId == orderId));

        Assert.Equal(2, await db.ProcessedMessages
            .CountAsync(m =>
                m.MessageId == messageA ||
                m.MessageId == messageB));
    }

    // NP06
    [Fact]
    public async Task ApprovedOrders_WithSameSeller_CreateSeparateNotifications()
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);

        var sellerId = Guid.NewGuid();

        var orderA = Guid.NewGuid();
        var orderB = Guid.NewGuid();

        await processor.ProcessApprovedOrderAsync(
            new ApprovedOrder(
                NewMessageId(),
                orderA,
                new[] { sellerId }));

        await processor.ProcessApprovedOrderAsync(
            new ApprovedOrder(
                NewMessageId(),
                orderB,
                new[] { sellerId }));

        var notifications = await db.Notifications
            .Where(n =>
                n.SellerId == sellerId &&
                (n.OrderId == orderA ||
                 n.OrderId == orderB))
            .ToListAsync();

        Assert.Equal(2, notifications.Count);

        Assert.Contains(
            notifications,
            n => n.OrderId == orderA);

        Assert.Contains(
            notifications,
            n => n.OrderId == orderB);
    }

    // NP07 - Invalid MessageId
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task ApprovedOrder_WithInvalidMessageId_IsRejected(
        string? messageId)
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);
        var orderId = Guid.NewGuid();

        var order = new ApprovedOrder(
            messageId!,
            orderId,
            new[] { Guid.NewGuid() });

        await Assert.ThrowsAsync<ArgumentException>(
            () => processor.ProcessApprovedOrderAsync(order));

        Assert.False(await db.Notifications
            .AnyAsync(n => n.OrderId == orderId));
    }

    // NP07 - MessageId exceeds maximum length
    [Fact]
    public async Task ApprovedOrder_WithTooLongMessageId_IsRejected()
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);
        var orderId = Guid.NewGuid();

        var order = new ApprovedOrder(
            new string('a', 256),
            orderId,
            new[] { Guid.NewGuid() });

        await Assert.ThrowsAsync<ArgumentException>(
            () => processor.ProcessApprovedOrderAsync(order));

        Assert.False(await db.Notifications
            .AnyAsync(n => n.OrderId == orderId));
    }

    // NP08
    [Fact]
    public async Task ApprovedOrder_WithEmptyOrderId_IsRejected()
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);
        var messageId = NewMessageId();

        var order = new ApprovedOrder(
            messageId,
            Guid.Empty,
            new[] { Guid.NewGuid() });

        await Assert.ThrowsAsync<ArgumentException>(
            () => processor.ProcessApprovedOrderAsync(order));

        Assert.False(await db.ProcessedMessages
            .AnyAsync(m => m.MessageId == messageId));
    }

    // NP09 - Empty seller collection
    [Fact]
    public async Task ApprovedOrder_WithoutSellers_IsRejected()
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);
        var messageId = NewMessageId();

        var order = new ApprovedOrder(
            messageId,
            Guid.NewGuid(),
            Array.Empty<Guid>());

        await Assert.ThrowsAsync<ArgumentException>(
            () => processor.ProcessApprovedOrderAsync(order));

        Assert.False(await db.ProcessedMessages
            .AnyAsync(m => m.MessageId == messageId));
    }

    // NP09 - Empty SellerId
    [Fact]
    public async Task ApprovedOrder_WithEmptySellerId_IsRejected()
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);
        var messageId = NewMessageId();
        var orderId = Guid.NewGuid();

        var order = new ApprovedOrder(
            messageId,
            orderId,
            new[] { Guid.NewGuid(), Guid.Empty });

        await Assert.ThrowsAsync<ArgumentException>(
            () => processor.ProcessApprovedOrderAsync(order));

        Assert.False(await db.ProcessedMessages
            .AnyAsync(m => m.MessageId == messageId));

        Assert.False(await db.Notifications
            .AnyAsync(n => n.OrderId == orderId));
    }

    // NP09 - Null seller collection
    [Fact]
    public async Task ApprovedOrder_WithNullSellers_IsRejected()
    {
        await using var db = TestDatabase.CreateContext();

        var processor = CreateProcessor(db);
        var messageId = NewMessageId();

        var order = new ApprovedOrder(
            messageId,
            Guid.NewGuid(),
            null!);

        await Assert.ThrowsAsync<ArgumentException>(
            () => processor.ProcessApprovedOrderAsync(order));

        Assert.False(await db.ProcessedMessages
            .AnyAsync(m => m.MessageId == messageId));
    }

    // NP10
    [Fact]
    public async Task ConcurrentProcessing_WithSameMessageId_CreatesNoDuplicates()
    {
        var order = new ApprovedOrder(
            NewMessageId(),
            Guid.NewGuid(),
            new[] { Guid.NewGuid(), Guid.NewGuid() });

        var tasks = Enumerable.Range(0, 10)
            .Select(async _ =>
            {
                await using var db =
                    TestDatabase.CreateContext();

                var processor = CreateProcessor(db);

                await processor.ProcessApprovedOrderAsync(
                    order);
            })
            .ToArray();

        await Task.WhenAll(tasks);

        await using var verificationDb =
            TestDatabase.CreateContext();

        Assert.Equal(2, await verificationDb.Notifications
            .CountAsync(n => n.OrderId == order.OrderId));

        Assert.Equal(1, await verificationDb.ProcessedMessages
            .CountAsync(m => m.MessageId == order.MessageId));
    }

    // NP11
    [Fact]
    public async Task ConcurrentProcessing_WithDifferentMessageIds_CreatesNoDuplicates()
    {
        var orderId = Guid.NewGuid();

        var sellerIds = new[]
        {
            Guid.NewGuid(),
            Guid.NewGuid()
        };

        var messageIds = Enumerable.Range(0, 10)
            .Select(_ => NewMessageId())
            .ToArray();

        var tasks = messageIds
            .Select(async messageId =>
            {
                await using var db =
                    TestDatabase.CreateContext();

                var processor = CreateProcessor(db);

                await processor.ProcessApprovedOrderAsync(
                    new ApprovedOrder(
                        messageId,
                        orderId,
                        sellerIds));
            })
            .ToArray();

        await Task.WhenAll(tasks);

        await using var verificationDb =
            TestDatabase.CreateContext();

        var notifications = await verificationDb.Notifications
            .Where(n => n.OrderId == orderId)
            .ToListAsync();

        Assert.Equal(2, notifications.Count);

        Assert.Equal(
            sellerIds.OrderBy(id => id).ToArray(),
            notifications
                .Select(n => n.SellerId)
                .OrderBy(id => id)
                .ToArray());

        Assert.Equal(10, await verificationDb.ProcessedMessages
            .CountAsync(m => messageIds.Contains(m.MessageId)));
    }

    // NP12
    [Fact]
    public async Task ProcessingFailure_RollsBackEntireTransaction()
    {
        await using var db = TestDatabase.CreateContext();

        Assert.Equal(
            "NotificationTestDb",
            db.Database.GetDbConnection().Database);

        var orderId = Guid.NewGuid();
        var messageId = NewMessageId();

        // Ensure that the failing seller is processed last.
        var sellers = new[]
        {
            Guid.NewGuid(),
            Guid.NewGuid()
        }
        .OrderBy(id => id)
        .ToArray();

        var failingSeller = sellers[1];

        var constraintName =
            $"test_rollback_{Guid.NewGuid():N}";

        // Force a database failure for the second seller.
        // Test-only DDL using internally generated GUID values.
        // PostgreSQL DDL identifiers cannot be parameterized.
#pragma warning disable EF1002
        await db.Database.ExecuteSqlRawAsync(
            $"""
            ALTER TABLE "Notifications"
            ADD CONSTRAINT "{constraintName}"
            CHECK ("SellerId" <> '{failingSeller}'::uuid)
            """);
#pragma warning restore EF1002

        try
        {
            var processor = CreateProcessor(db);

            var order = new ApprovedOrder(
                messageId,
                orderId,
                sellers);

            var exception =
                await Assert.ThrowsAsync<PostgresException>(
                    () => processor.ProcessApprovedOrderAsync(
                        order));

            Assert.Equal(
                PostgresErrorCodes.CheckViolation,
                exception.SqlState);

            Assert.Equal(
                constraintName,
                exception.ConstraintName);

            // Verify using a separate database context.
            await using var verificationDb =
                TestDatabase.CreateContext();

            Assert.False(
                await verificationDb.Notifications
                    .AnyAsync(n => n.OrderId == orderId));

            Assert.False(
                await verificationDb.ProcessedMessages
                    .AnyAsync(m => m.MessageId == messageId));
        }
        finally
        {
            // Always remove the temporary test constraint.
            // The constraint name is internally generated.
#pragma warning disable EF1002
            await db.Database.ExecuteSqlRawAsync(
                $"""
                ALTER TABLE "Notifications"
                DROP CONSTRAINT IF EXISTS "{constraintName}"
                """);
#pragma warning restore EF1002
        }

        // Verify that the failed message can be retried.
        await using var retryDb =
            TestDatabase.CreateContext();

        var retryProcessor = CreateProcessor(retryDb);

        await retryProcessor.ProcessApprovedOrderAsync(
            new ApprovedOrder(
                messageId,
                orderId,
                sellers));

        Assert.Equal(2, await retryDb.Notifications
            .CountAsync(n => n.OrderId == orderId));

        Assert.Equal(1, await retryDb.ProcessedMessages
            .CountAsync(m => m.MessageId == messageId));
    }
}
