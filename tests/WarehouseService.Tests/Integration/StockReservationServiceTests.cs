using Microsoft.EntityFrameworkCore;
using WarehouseService.Data;
using WarehouseService.DTOs;
using WarehouseService.Models;
using WarehouseService.Services;
using WarehouseService.Validation;

namespace WarehouseService.Tests.Integration;

public class StockReservationServiceTests : IClassFixture<WarehouseDatabaseFixture>, IAsyncLifetime
{
    private readonly WarehouseDatabaseFixture _fixture;

    public StockReservationServiceTests(WarehouseDatabaseFixture fixture)
    {
        // Reuse the database fixture across all tests in this class.
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        // Ensure that each test starts with an empty database.
        await _fixture.ResetDatabaseAsync();
    }

    public Task DisposeAsync()
    {
        // The shared fixture handles container cleanup.
        return Task.CompletedTask;
    }

    [Fact]
    public async Task DatabaseConnection_ShouldBeAvailable()
    {
        // Arrange
        await using WarehouseDbContext dbContext = _fixture.CreateDbContext();

        // Act
        bool canConnect = await dbContext.Database.CanConnectAsync();

        // Assert
        Assert.True(canConnect);
    }

    [Fact]
    public async Task ReserveStockAsync_WithSufficientStock_ShouldFulfillOrder()
    {
        // Arrange
        InventoryItem inventoryItem = await CreateInventoryItemAsync(10);
        OrderMessageDto message = CreateOrderMessage(inventoryItem.ProductId, 6);

        await using WarehouseDbContext dbContext = _fixture.CreateDbContext();

        OrderMessageValidator validator = new OrderMessageValidator();
        StockReservationService service = new StockReservationService(dbContext, validator);

        // Act
        StockReservation reservation = await service.ReserveStockAsync(message);

        // Assert the returned reservation.
        Assert.Equal(ReservationStatus.Fulfilled, reservation.Status);
        Assert.Equal(message.Envelope.Body.OrderId, reservation.OrderId);

        StockReservationItem reservationItem = Assert.Single(reservation.Items);

        Assert.Equal(6, reservationItem.RequestedQuantity);
        Assert.Equal(6, reservationItem.ReservedQuantity);
        Assert.Equal(inventoryItem.ProductId, reservationItem.ProductId);

        // Use a fresh context to verify persisted database state.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        InventoryItem updatedInventory = await verificationContext.InventoryItems.SingleAsync();

        Assert.Equal(4, updatedInventory.AvailableQuantity);

        StockReservation savedReservation = await verificationContext.StockReservations
            .Include(reservation => reservation.Items)
            .SingleAsync();

        Assert.Equal(reservation.Id, savedReservation.Id);
        Assert.Equal(message.Envelope.Body.OrderId, savedReservation.OrderId);
        Assert.Equal(ReservationStatus.Fulfilled, savedReservation.Status);

        StockReservationItem savedItem = Assert.Single(savedReservation.Items);

        Assert.Equal(6, savedItem.RequestedQuantity);
        Assert.Equal(6, savedItem.ReservedQuantity);
        Assert.Equal(inventoryItem.ProductId, savedItem.ProductId);
        Assert.Equal((Guid?)inventoryItem.Id, savedItem.InventoryItemId);
    }

    [Fact]
    public async Task ReserveStockAsync_WithInsufficientStock_ShouldPartiallyFulfillOrder()
    {
        // Arrange
        InventoryItem inventoryItem = await CreateInventoryItemAsync(10);
        OrderMessageDto message = CreateOrderMessage(inventoryItem.ProductId, 12);

        await using WarehouseDbContext dbContext = _fixture.CreateDbContext();

        OrderMessageValidator validator = new OrderMessageValidator();
        StockReservationService service = new StockReservationService(dbContext, validator);

        // Act
        StockReservation reservation = await service.ReserveStockAsync(message);

        // Assert the returned reservation.
        Assert.Equal(ReservationStatus.PartiallyFulfilled, reservation.Status);
        Assert.Equal(message.Envelope.Body.OrderId, reservation.OrderId);

        StockReservationItem reservationItem = Assert.Single(reservation.Items);

        Assert.Equal(12, reservationItem.RequestedQuantity);
        Assert.Equal(10, reservationItem.ReservedQuantity);
        Assert.Equal(inventoryItem.ProductId, reservationItem.ProductId);

        // Verify that inventory and reservation changes are persisted.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        InventoryItem updatedInventory = await verificationContext.InventoryItems.SingleAsync();

        Assert.Equal(0, updatedInventory.AvailableQuantity);

        StockReservation savedReservation = await verificationContext.StockReservations
            .Include(reservation => reservation.Items)
            .SingleAsync();

        Assert.Equal(reservation.Id, savedReservation.Id);
        Assert.Equal(message.Envelope.Body.OrderId, savedReservation.OrderId);
        Assert.Equal(ReservationStatus.PartiallyFulfilled, savedReservation.Status);

        StockReservationItem savedItem = Assert.Single(savedReservation.Items);

        Assert.Equal(12, savedItem.RequestedQuantity);
        Assert.Equal(10, savedItem.ReservedQuantity);
        Assert.Equal(inventoryItem.ProductId, savedItem.ProductId);
        Assert.Equal((Guid?)inventoryItem.Id, savedItem.InventoryItemId);
    }

    [Fact]
    public async Task ReserveStockAsync_WithEmptyStock_ShouldRejectOrder()
    {
        // Arrange
        InventoryItem inventoryItem = await CreateInventoryItemAsync(0);
        OrderMessageDto message = CreateOrderMessage(inventoryItem.ProductId, 6);

        await using WarehouseDbContext dbContext = _fixture.CreateDbContext();

        OrderMessageValidator validator = new OrderMessageValidator();
        StockReservationService service = new StockReservationService(dbContext, validator);

        // Act
        StockReservation reservation = await service.ReserveStockAsync(message);

        // Assert the returned reservation.
        Assert.Equal(ReservationStatus.Rejected, reservation.Status);
        Assert.Equal(message.Envelope.Body.OrderId, reservation.OrderId);

        StockReservationItem reservationItem = Assert.Single(reservation.Items);

        Assert.Equal(6, reservationItem.RequestedQuantity);
        Assert.Equal(0, reservationItem.ReservedQuantity);
        Assert.Equal(inventoryItem.ProductId, reservationItem.ProductId);

        // Verify that inventory remains unchanged and rejection is persisted.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        InventoryItem updatedInventory = await verificationContext.InventoryItems.SingleAsync();

        Assert.Equal(0, updatedInventory.AvailableQuantity);

        StockReservation savedReservation = await verificationContext.StockReservations
            .Include(reservation => reservation.Items)
            .SingleAsync();

        Assert.Equal(reservation.Id, savedReservation.Id);
        Assert.Equal(message.Envelope.Body.OrderId, savedReservation.OrderId);
        Assert.Equal(ReservationStatus.Rejected, savedReservation.Status);

        StockReservationItem savedItem = Assert.Single(savedReservation.Items);

        Assert.Equal(6, savedItem.RequestedQuantity);
        Assert.Equal(0, savedItem.ReservedQuantity);
        Assert.Equal(inventoryItem.ProductId, savedItem.ProductId);
        Assert.Equal((Guid?)inventoryItem.Id, savedItem.InventoryItemId);
    }

    private async Task<InventoryItem> CreateInventoryItemAsync(int availableQuantity)
    {
        // Use a separate context to persist test inventory.
        await using WarehouseDbContext dbContext = _fixture.CreateDbContext();

        InventoryItem inventoryItem = new InventoryItem
        {
            Id = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            BookId = Guid.NewGuid(),
            SellerId = Guid.NewGuid(),
            AvailableQuantity = availableQuantity
        };

        dbContext.InventoryItems.Add(inventoryItem);

        await dbContext.SaveChangesAsync();

        return inventoryItem;
    }

    private OrderMessageDto CreateOrderMessage(Guid productId, int quantity)
    {
        // Create a valid order message for reservation testing.
        OrderMessageDto message = new OrderMessageDto
        {
            MessageId = Guid.NewGuid(),
            Envelope = new OrderEnvelopeDto
            {
                Header = new OrderHeaderDto
                {
                    Timestamp = DateTimeOffset.UtcNow,
                    SenderId = Guid.NewGuid(),
                    SenderType = "System",
                    MessageType = "Order",
                    Version = "1.0"
                },

                Body = new OrderBodyDto
                {
                    OrderId = Guid.NewGuid(),
                    Status = ReservationStatus.Pending,
                    OrderLineCount = 1,
                    QuantityTotal = quantity,
                    ReservedTotal = 0,
                    TotalAmount = quantity * 100m,
                    TotalDiscount = 0,

                    Customer = new CustomerDto
                    {
                        CustomerId = Guid.NewGuid()
                    },

                    Shipment = new ShipmentDto
                    {
                        Provider = Guid.NewGuid()
                    },

                    OrderLines = new List<OrderLineDto>
                {
                    new OrderLineDto
                    {
                        LineNumber = 1,
                        ProductId = productId,
                        Quantity = quantity,
                        Reserved = 0,
                        Price = 100m,
                        Discount = 0
                    }
                }
                }
            }
        };

        return message;
    }

    [Fact]
    public async Task ReserveStockAsync_WithUnknownProduct_ShouldRejectOrder()
    {
        // Arrange
        Guid unknownProductId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(unknownProductId, 6);

        await using WarehouseDbContext dbContext = _fixture.CreateDbContext();

        OrderMessageValidator validator = new OrderMessageValidator();
        StockReservationService service = new StockReservationService(dbContext, validator);

        // Act
        StockReservation reservation = await service.ReserveStockAsync(message);

        // Assert the returned reservation.
        Assert.Equal(ReservationStatus.Rejected, reservation.Status);
        Assert.Equal(message.Envelope.Body.OrderId, reservation.OrderId);

        StockReservationItem reservationItem = Assert.Single(reservation.Items);

        Assert.Equal(6, reservationItem.RequestedQuantity);
        Assert.Equal(0, reservationItem.ReservedQuantity);
        Assert.Equal(unknownProductId, reservationItem.ProductId);
        Assert.Null(reservationItem.InventoryItemId);

        // Verify that no inventory was created for the unknown product.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        Assert.Equal(0, await verificationContext.InventoryItems.CountAsync());

        // Verify that the rejected reservation is persisted.
        StockReservation savedReservation = await verificationContext.StockReservations
            .Include(reservation => reservation.Items)
            .SingleAsync();

        Assert.Equal(reservation.Id, savedReservation.Id);
        Assert.Equal(message.Envelope.Body.OrderId, savedReservation.OrderId);
        Assert.Equal(ReservationStatus.Rejected, savedReservation.Status);

        StockReservationItem savedItem = Assert.Single(savedReservation.Items);

        Assert.Equal(6, savedItem.RequestedQuantity);
        Assert.Equal(0, savedItem.ReservedQuantity);
        Assert.Equal(unknownProductId, savedItem.ProductId);
        Assert.Null(savedItem.InventoryItemId);
    }

    [Fact]
    public async Task ReserveStockAsync_WithMultipleProducts_ShouldReserveAvailableStock()
    {
        // Arrange
        InventoryItem firstInventoryItem = await CreateInventoryItemAsync(10);
        InventoryItem secondInventoryItem = await CreateInventoryItemAsync(5);

        OrderMessageDto message = CreateOrderMessage(firstInventoryItem.ProductId, 6);

        // Extend the order with a second product.
        OrderLineDto secondOrderLine = new OrderLineDto
        {
            LineNumber = 2,
            ProductId = secondInventoryItem.ProductId,
            Quantity = 8,
            Reserved = 0,
            Price = 100m,
            Discount = 0
        };

        message.Envelope.Body.OrderLines.Add(secondOrderLine);

        // Update order totals to reflect both order lines.
        message.Envelope.Body.OrderLineCount = 2;
        message.Envelope.Body.QuantityTotal = 14;
        message.Envelope.Body.TotalAmount = 1400m;

        await using WarehouseDbContext dbContext = _fixture.CreateDbContext();

        OrderMessageValidator validator = new OrderMessageValidator();
        StockReservationService service = new StockReservationService(dbContext, validator);

        // Act
        StockReservation reservation = await service.ReserveStockAsync(message);

        // Assert the overall reservation result.
        Assert.Equal(ReservationStatus.PartiallyFulfilled, reservation.Status);
        Assert.Equal(message.Envelope.Body.OrderId, reservation.OrderId);
        Assert.Equal(2, reservation.Items.Count);

        // Verify persisted database state using a fresh context.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        InventoryItem firstUpdatedInventory = await verificationContext.InventoryItems.SingleAsync(item => item.ProductId == firstInventoryItem.ProductId);

        InventoryItem secondUpdatedInventory = await verificationContext.InventoryItems.SingleAsync(item => item.ProductId == secondInventoryItem.ProductId);

        Assert.Equal(4, firstUpdatedInventory.AvailableQuantity);
        Assert.Equal(0, secondUpdatedInventory.AvailableQuantity);

        StockReservation savedReservation = await verificationContext.StockReservations
            .Include(reservation => reservation.Items)
            .SingleAsync();

        Assert.Equal(reservation.Id, savedReservation.Id);
        Assert.Equal(message.Envelope.Body.OrderId, savedReservation.OrderId);
        Assert.Equal(ReservationStatus.PartiallyFulfilled, savedReservation.Status);
        Assert.Equal(2, savedReservation.Items.Count);

        // Verify that each reservation line matches its original product.
        StockReservationItem firstSavedItem = Assert.Single(savedReservation.Items, item => item.LineNumber == 1);

        StockReservationItem secondSavedItem = Assert.Single(savedReservation.Items, item => item.LineNumber == 2);

        Assert.Equal(firstInventoryItem.ProductId, firstSavedItem.ProductId);
        Assert.Equal((Guid?)firstInventoryItem.Id, firstSavedItem.InventoryItemId);
        Assert.Equal(6, firstSavedItem.RequestedQuantity);
        Assert.Equal(6, firstSavedItem.ReservedQuantity);

        Assert.Equal(secondInventoryItem.ProductId, secondSavedItem.ProductId);
        Assert.Equal((Guid?)secondInventoryItem.Id, secondSavedItem.InventoryItemId);
        Assert.Equal(8, secondSavedItem.RequestedQuantity);
        Assert.Equal(5, secondSavedItem.ReservedQuantity);
    }

    [Fact]
    public async Task ReserveStockAsync_WithRepeatedProduct_ShouldPreventOverselling()
    {
        // Arrange
        InventoryItem inventoryItem = await CreateInventoryItemAsync(10);

        OrderMessageDto message = CreateOrderMessage(inventoryItem.ProductId, 6);

        // Add another order line referencing the same product.
        OrderLineDto secondOrderLine = new OrderLineDto
        {
            LineNumber = 2,
            ProductId = inventoryItem.ProductId,
            Quantity = 8,
            Reserved = 0,
            Price = 100m,
            Discount = 0
        };

        message.Envelope.Body.OrderLines.Add(secondOrderLine);

        // Update order totals to reflect both order lines.
        message.Envelope.Body.OrderLineCount = 2;
        message.Envelope.Body.QuantityTotal = 14;
        message.Envelope.Body.TotalAmount = 1400m;

        await using WarehouseDbContext dbContext = _fixture.CreateDbContext();

        OrderMessageValidator validator = new OrderMessageValidator();
        StockReservationService service = new StockReservationService(dbContext, validator);

        // Act
        StockReservation reservation = await service.ReserveStockAsync(message);

        // Assert the overall reservation result.
        Assert.Equal(ReservationStatus.PartiallyFulfilled, reservation.Status);
        Assert.Equal(message.Envelope.Body.OrderId, reservation.OrderId);
        Assert.Equal(2, reservation.Items.Count);

        // Verify persisted database state using a fresh context.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        InventoryItem updatedInventory = await verificationContext.InventoryItems.SingleAsync();

        Assert.Equal(0, updatedInventory.AvailableQuantity);

        StockReservation savedReservation = await verificationContext.StockReservations
            .Include(reservation => reservation.Items)
            .SingleAsync();

        Assert.Equal(reservation.Id, savedReservation.Id);
        Assert.Equal(message.Envelope.Body.OrderId, savedReservation.OrderId);
        Assert.Equal(ReservationStatus.PartiallyFulfilled, savedReservation.Status);
        Assert.Equal(2, savedReservation.Items.Count);

        // Verify that both lines share the same inventory item.
        StockReservationItem firstSavedItem = Assert.Single(savedReservation.Items, item => item.LineNumber == 1);

        StockReservationItem secondSavedItem = Assert.Single(savedReservation.Items, item => item.LineNumber == 2);

        Assert.Equal(inventoryItem.ProductId, firstSavedItem.ProductId);
        Assert.Equal((Guid?)inventoryItem.Id, firstSavedItem.InventoryItemId);
        Assert.Equal(6, firstSavedItem.RequestedQuantity);
        Assert.Equal(6, firstSavedItem.ReservedQuantity);

        Assert.Equal(inventoryItem.ProductId, secondSavedItem.ProductId);
        Assert.Equal((Guid?)inventoryItem.Id, secondSavedItem.InventoryItemId);
        Assert.Equal(8, secondSavedItem.RequestedQuantity);
        Assert.Equal(4, secondSavedItem.ReservedQuantity);

        // Ensure the total reserved quantity never exceeds the original stock.
        int totalReservedQuantity = firstSavedItem.ReservedQuantity + secondSavedItem.ReservedQuantity;

        Assert.Equal(10, totalReservedQuantity);
    }

    [Fact]
    public async Task ReserveStockAsync_WithInvalidOrder_ShouldRejectWithoutDatabaseChanges()
    {
        // Arrange
        InventoryItem inventoryItem = await CreateInventoryItemAsync(10);
        OrderMessageDto message = CreateOrderMessage(inventoryItem.ProductId, -5);

        await using WarehouseDbContext dbContext = _fixture.CreateDbContext();

        OrderMessageValidator validator = new OrderMessageValidator();
        StockReservationService service = new StockReservationService(dbContext, validator);

        // Act and assert that invalid orders are rejected.
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(() => service.ReserveStockAsync(message));

        Assert.Contains("Quantity must be greater than zero", exception.Message);

        // Verify that the invalid order did not modify persisted data.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        InventoryItem updatedInventory = await verificationContext.InventoryItems.SingleAsync();

        Assert.Equal(10, updatedInventory.AvailableQuantity);

        Assert.Equal(0, await verificationContext.StockReservations.CountAsync());
        Assert.Equal(0, await verificationContext.StockReservationItems.CountAsync());
    }

    [Fact]
    public async Task ReserveStockAsync_WithDuplicateOrder_ShouldReturnExistingReservation()
    {
        // Arrange
        InventoryItem inventoryItem = await CreateInventoryItemAsync(10);
        OrderMessageDto message = CreateOrderMessage(inventoryItem.ProductId, 6);

        OrderMessageValidator validator = new OrderMessageValidator();

        await using WarehouseDbContext firstContext = _fixture.CreateDbContext();

        StockReservationService firstService = new StockReservationService(firstContext, validator);

        // Act - process the original order.
        StockReservation firstReservation = await firstService.ReserveStockAsync(message);

        // Use a separate context to simulate message redelivery.
        await using WarehouseDbContext secondContext = _fixture.CreateDbContext();

        StockReservationService secondService = new StockReservationService(secondContext, validator);

        StockReservation secondReservation = await secondService.ReserveStockAsync(message);

        // Verify that the original reservation is returned.
        Assert.Equal(firstReservation.Id, secondReservation.Id);
        Assert.Equal(firstReservation.OrderId, secondReservation.OrderId);
        // Allow for the difference in timestamp precision between .NET and PostgreSQL.
        Assert.Equal(firstReservation.CreatedAt, secondReservation.CreatedAt, TimeSpan.FromTicks(10));
        Assert.Equal(ReservationStatus.Fulfilled, firstReservation.Status);
        Assert.Equal(ReservationStatus.Fulfilled, secondReservation.Status);

        StockReservationItem firstItem = Assert.Single(firstReservation.Items);
        StockReservationItem secondItem = Assert.Single(secondReservation.Items);

        Assert.Equal(firstItem.Id, secondItem.Id);
        Assert.Equal(6, firstItem.ReservedQuantity);
        Assert.Equal(6, secondItem.ReservedQuantity);

        // Verify that the duplicate order did not modify inventory again.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        InventoryItem updatedInventory = await verificationContext.InventoryItems.SingleAsync();

        Assert.Equal(4, updatedInventory.AvailableQuantity);

        // Ensure that only the original reservation is persisted.
        Assert.Equal(1, await verificationContext.StockReservations.CountAsync());
        Assert.Equal(1, await verificationContext.StockReservationItems.CountAsync());
    }
    [Fact]
    public async Task ReserveStockAsync_WithConflictingDuplicateOrder_ShouldThrowException()
    {
        // Arrange
        InventoryItem inventoryItem = await CreateInventoryItemAsync(10);

        OrderMessageDto originalMessage = CreateOrderMessage(inventoryItem.ProductId, 6);
        OrderMessageDto conflictingMessage = CreateOrderMessage(inventoryItem.ProductId, 8);

        // Reuse the original order ID with different order contents.
        conflictingMessage.Envelope.Body.OrderId = originalMessage.Envelope.Body.OrderId;

        OrderMessageValidator validator = new OrderMessageValidator();

        await using WarehouseDbContext firstContext = _fixture.CreateDbContext();

        StockReservationService firstService = new StockReservationService(firstContext, validator);

        // Process the original order.
        StockReservation originalReservation = await firstService.ReserveStockAsync(originalMessage);

        Assert.Equal(ReservationStatus.Fulfilled, originalReservation.Status);

        await using WarehouseDbContext secondContext = _fixture.CreateDbContext();

        StockReservationService secondService = new StockReservationService(secondContext, validator);

        // Act and assert that conflicting order contents are rejected.
        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() => secondService.ReserveStockAsync(conflictingMessage));

        Assert.Equal("OrderId already exists with different order lines.", exception.Message);

        // Verify that the conflicting order did not modify inventory.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        InventoryItem updatedInventory = await verificationContext.InventoryItems.SingleAsync();

        Assert.Equal(4, updatedInventory.AvailableQuantity);

        // Verify that the original reservation remains unchanged.
        StockReservation savedReservation = await verificationContext.StockReservations
            .Include(reservation => reservation.Items)
            .SingleAsync();

        Assert.Equal(originalReservation.Id, savedReservation.Id);
        Assert.Equal(originalMessage.Envelope.Body.OrderId, savedReservation.OrderId);
        Assert.Equal(ReservationStatus.Fulfilled, savedReservation.Status);

        StockReservationItem savedItem = Assert.Single(savedReservation.Items);

        Assert.Equal(inventoryItem.ProductId, savedItem.ProductId);
        Assert.Equal(6, savedItem.RequestedQuantity);
        Assert.Equal(6, savedItem.ReservedQuantity);

        Assert.Equal(1, await verificationContext.StockReservationItems.CountAsync());
    }

    [Fact]
    public async Task ReserveStockAsync_WithConcurrentOrders_ShouldPreventOverselling()
    {
        // Arrange
        InventoryItem inventoryItem = await CreateInventoryItemAsync(10);

        OrderMessageDto firstMessage = CreateOrderMessage(inventoryItem.ProductId, 8);
        OrderMessageDto secondMessage = CreateOrderMessage(inventoryItem.ProductId, 8);

        OrderMessageValidator validator = new OrderMessageValidator();

        await using WarehouseDbContext firstContext = _fixture.CreateDbContext();
        await using WarehouseDbContext secondContext = _fixture.CreateDbContext();

        StockReservationService firstService = new StockReservationService(firstContext, validator);
        StockReservationService secondService = new StockReservationService(secondContext, validator);

        // Act - start both reservations without waiting for either to complete.
        Task<StockReservation> firstTask = firstService.ReserveStockAsync(firstMessage);
        Task<StockReservation> secondTask = secondService.ReserveStockAsync(secondMessage);

        StockReservation[] reservations = await Task.WhenAll(firstTask, secondTask);

        // Verify that exactly one order is fully fulfilled.
        StockReservation fulfilledReservation = Assert.Single(reservations, reservation => reservation.Status == ReservationStatus.Fulfilled);

        StockReservation partiallyFulfilledReservation = Assert.Single(reservations, reservation => reservation.Status == ReservationStatus.PartiallyFulfilled);

        StockReservationItem fulfilledItem = Assert.Single(fulfilledReservation.Items);
        StockReservationItem partiallyFulfilledItem = Assert.Single(partiallyFulfilledReservation.Items);

        Assert.Equal(8, fulfilledItem.ReservedQuantity);
        Assert.Equal(2, partiallyFulfilledItem.ReservedQuantity);

        // Verify that the combined reservation does not exceed available stock.
        int totalReservedQuantity = fulfilledItem.ReservedQuantity + partiallyFulfilledItem.ReservedQuantity;

        Assert.Equal(10, totalReservedQuantity);

        // Verify persisted database state using a fresh context.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        InventoryItem updatedInventory = await verificationContext.InventoryItems.SingleAsync();

        Assert.Equal(0, updatedInventory.AvailableQuantity);

        Assert.Equal(2, await verificationContext.StockReservations.CountAsync());
        Assert.Equal(2, await verificationContext.StockReservationItems.CountAsync());

        List<StockReservationItem> savedItems = await verificationContext.StockReservationItems.ToListAsync();

        int totalSavedReservedQuantity = 0;

        foreach (StockReservationItem savedItem in savedItems)
        {
            Assert.Equal(inventoryItem.ProductId, savedItem.ProductId);
            Assert.Equal(8, savedItem.RequestedQuantity);

            totalSavedReservedQuantity += savedItem.ReservedQuantity;
        }

        Assert.Equal(10, totalSavedReservedQuantity);
    }

    [Fact]
    public async Task ReserveStockAsync_WithConcurrentDuplicateOrders_ShouldPreventDoubleReservation()
    {
        // Arrange
        InventoryItem inventoryItem = await CreateInventoryItemAsync(10);

        OrderMessageDto message = CreateOrderMessage(inventoryItem.ProductId, 6);

        OrderMessageValidator validator = new OrderMessageValidator();

        await using WarehouseDbContext firstContext = _fixture.CreateDbContext();
        await using WarehouseDbContext secondContext = _fixture.CreateDbContext();

        StockReservationService firstService = new StockReservationService(firstContext, validator);
        StockReservationService secondService = new StockReservationService(secondContext, validator);

        // Act - simulate concurrent processing of the same order.
        Task<StockReservation> firstTask = firstService.ReserveStockAsync(message);
        Task<StockReservation> secondTask = secondService.ReserveStockAsync(message);

        StockReservation[] reservations = await Task.WhenAll(firstTask, secondTask);

        StockReservation firstReservation = reservations[0];
        StockReservation secondReservation = reservations[1];

        // Verify that both operations return the same reservation.
        Assert.Equal(firstReservation.Id, secondReservation.Id);
        Assert.Equal(message.Envelope.Body.OrderId, firstReservation.OrderId);
        Assert.Equal(message.Envelope.Body.OrderId, secondReservation.OrderId);

        Assert.Equal(ReservationStatus.Fulfilled, firstReservation.Status);
        Assert.Equal(ReservationStatus.Fulfilled, secondReservation.Status);

        StockReservationItem firstItem = Assert.Single(firstReservation.Items);
        StockReservationItem secondItem = Assert.Single(secondReservation.Items);

        Assert.Equal(firstItem.Id, secondItem.Id);
        Assert.Equal(6, firstItem.ReservedQuantity);
        Assert.Equal(6, secondItem.ReservedQuantity);

        // Verify that inventory was only reduced once.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        InventoryItem updatedInventory = await verificationContext.InventoryItems.SingleAsync();

        Assert.Equal(4, updatedInventory.AvailableQuantity);

        // Verify that only one reservation was persisted.
        StockReservation savedReservation = await verificationContext.StockReservations
            .Include(reservation => reservation.Items)
            .SingleAsync();

        Assert.Equal(firstReservation.Id, savedReservation.Id);
        Assert.Equal(message.Envelope.Body.OrderId, savedReservation.OrderId);
        Assert.Equal(ReservationStatus.Fulfilled, savedReservation.Status);

        StockReservationItem savedItem = Assert.Single(savedReservation.Items);

        Assert.Equal(firstItem.Id, savedItem.Id);
        Assert.Equal(inventoryItem.ProductId, savedItem.ProductId);
        Assert.Equal(6, savedItem.RequestedQuantity);
        Assert.Equal(6, savedItem.ReservedQuantity);

        Assert.Equal(1, await verificationContext.StockReservationItems.CountAsync());
    }

    [Fact]
    public async Task ReserveStockAsync_WithFailureBeforeCommit_ShouldRollbackTransaction()
    {
        // Arrange
        InventoryItem inventoryItem = await CreateInventoryItemAsync(10);

        OrderMessageDto message = CreateOrderMessage(inventoryItem.ProductId, 6);

        RollbackTestInterceptor interceptor = new RollbackTestInterceptor();

        await using WarehouseDbContext dbContext = _fixture.CreateDbContext(interceptor);

        OrderMessageValidator validator = new OrderMessageValidator();

        StockReservationService service = new StockReservationService(dbContext, validator);

        // Act - simulate a failure after saving changes but before committing.
        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ReserveStockAsync(message));

        Assert.Equal("Simulated failure before transaction commit.", exception.Message);

        // Ensure that the intended failure was actually triggered.
        Assert.True(interceptor.FailureTriggered);

        // Verify that the transaction rolled back all database changes.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        InventoryItem updatedInventory = await verificationContext.InventoryItems.SingleAsync();

        Assert.Equal(10, updatedInventory.AvailableQuantity);

        Assert.Equal(0, await verificationContext.StockReservations.CountAsync());
        Assert.Equal(0, await verificationContext.StockReservationItems.CountAsync());
    }

    [Fact]
    public async Task ReserveStockAsync_WithReversedProductOrder_ShouldCompleteWithoutDeadlock()
    {
        // Arrange
        InventoryItem firstInventoryItem = await CreateInventoryItemAsync(10);
        InventoryItem secondInventoryItem = await CreateInventoryItemAsync(10);

        // Create the first order with products A and B.
        OrderMessageDto firstMessage = CreateOrderMessage(firstInventoryItem.ProductId, 6);

        firstMessage.Envelope.Body.OrderLines.Add(new OrderLineDto
        {
            LineNumber = 2,
            ProductId = secondInventoryItem.ProductId,
            Quantity = 6,
            Reserved = 0,
            Price = 100m,
            Discount = 0
        });

        firstMessage.Envelope.Body.OrderLineCount = 2;
        firstMessage.Envelope.Body.QuantityTotal = 12;
        firstMessage.Envelope.Body.TotalAmount = 1200m;

        // Create the second order with the reversed product order.
        OrderMessageDto secondMessage = CreateOrderMessage(secondInventoryItem.ProductId, 6);

        secondMessage.Envelope.Body.OrderLines.Add(new OrderLineDto
        {
            LineNumber = 2,
            ProductId = firstInventoryItem.ProductId,
            Quantity = 6,
            Reserved = 0,
            Price = 100m,
            Discount = 0
        });

        secondMessage.Envelope.Body.OrderLineCount = 2;
        secondMessage.Envelope.Body.QuantityTotal = 12;
        secondMessage.Envelope.Body.TotalAmount = 1200m;

        OrderMessageValidator validator = new OrderMessageValidator();

        await using WarehouseDbContext firstContext = _fixture.CreateDbContext();
        await using WarehouseDbContext secondContext = _fixture.CreateDbContext();

        StockReservationService firstService = new StockReservationService(firstContext, validator);
        StockReservationService secondService = new StockReservationService(secondContext, validator);

        // Limit execution time to prevent the test from waiting indefinitely.
        using CancellationTokenSource cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        // Act - process both orders concurrently.
        Task<StockReservation> firstTask = firstService.ReserveStockAsync(firstMessage, cancellationTokenSource.Token);
        Task<StockReservation> secondTask = secondService.ReserveStockAsync(secondMessage, cancellationTokenSource.Token);

        StockReservation[] reservations = await Task.WhenAll(firstTask, secondTask);

        // Verify that both reservations completed successfully.
        StockReservation fulfilledReservation = Assert.Single(reservations, reservation => reservation.Status == ReservationStatus.Fulfilled);

        StockReservation partiallyFulfilledReservation = Assert.Single(reservations, reservation => reservation.Status == ReservationStatus.PartiallyFulfilled);

        Assert.Equal(2, fulfilledReservation.Items.Count);
        Assert.Equal(2, partiallyFulfilledReservation.Items.Count);

        // Verify the quantities reserved by each transaction.
        foreach (StockReservationItem item in fulfilledReservation.Items)
        {
            Assert.Equal(6, item.ReservedQuantity);
        }

        foreach (StockReservationItem item in partiallyFulfilledReservation.Items)
        {
            Assert.Equal(4, item.ReservedQuantity);
        }

        // Verify persisted database state using a fresh context.
        await using WarehouseDbContext verificationContext = _fixture.CreateDbContext();

        List<InventoryItem> updatedInventoryItems = await verificationContext.InventoryItems.ToListAsync();

        Assert.Equal(2, updatedInventoryItems.Count);

        foreach (InventoryItem inventoryItem in updatedInventoryItems)
        {
            Assert.Equal(0, inventoryItem.AvailableQuantity);
        }

        Assert.Equal(2, await verificationContext.StockReservations.CountAsync());
        Assert.Equal(4, await verificationContext.StockReservationItems.CountAsync());

        List<StockReservationItem> savedItems = await verificationContext.StockReservationItems.ToListAsync();

        int totalReservedQuantity = 0;

        foreach (StockReservationItem savedItem in savedItems)
        {
            totalReservedQuantity += savedItem.ReservedQuantity;
        }

        Assert.Equal(20, totalReservedQuantity);
    }
}