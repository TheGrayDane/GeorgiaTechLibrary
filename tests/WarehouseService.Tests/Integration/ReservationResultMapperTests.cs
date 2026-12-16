using WarehouseService.DTOs;
using WarehouseService.Models;
using WarehouseService.Messaging;

namespace WarehouseService.Tests;

public class ReservationResultMapperTests
{
    private readonly ReservationResultMapper _mapper;
    private readonly Guid _senderId;

    public ReservationResultMapperTests()
    {
        _mapper = new ReservationResultMapper();
        _senderId = Guid.NewGuid();
    }

    [Fact]
    public void MapReservationResult_FullyReserved_ReturnsFulfilledStatus()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 10, ReservationStatus.Fulfilled);

        // Act
        OrderMessageDto result = _mapper.MapReservationResult(message, reservation, _senderId);

        // Assert
        Assert.Equal(ReservationStatus.Fulfilled, result.Envelope.Body.Status);
        Assert.Equal(10, result.Envelope.Body.QuantityTotal);
        Assert.Equal(10, result.Envelope.Body.ReservedTotal);
        Assert.Equal(10, result.Envelope.Body.OrderLines[0].Reserved);
    }

    [Fact]
    public void MapReservationResult_PartiallyReserved_ReturnsPartiallyFulfilledStatus()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 6, ReservationStatus.PartiallyFulfilled);

        // Act
        OrderMessageDto result = _mapper.MapReservationResult(message, reservation, _senderId);

        // Assert
        Assert.Equal(ReservationStatus.PartiallyFulfilled, result.Envelope.Body.Status);
        Assert.Equal(10, result.Envelope.Body.QuantityTotal);
        Assert.Equal(6, result.Envelope.Body.ReservedTotal);
        Assert.Equal(6, result.Envelope.Body.OrderLines[0].Reserved);
    }

    [Fact]
    public void MapReservationResult_NoStockReserved_ReturnsRejectedStatus()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 0, ReservationStatus.Rejected);

        // Act
        OrderMessageDto result = _mapper.MapReservationResult(message, reservation, _senderId);

        // Assert
        Assert.Equal(ReservationStatus.Rejected, result.Envelope.Body.Status);
        Assert.Equal(10, result.Envelope.Body.QuantityTotal);
        Assert.Equal(0, result.Envelope.Body.ReservedTotal);
        Assert.Equal(0, result.Envelope.Body.OrderLines[0].Reserved);
    }

    [Fact]
    public void MapReservationResult_MultipleOrderLines_MapsCorrectQuantities()
    {
        // Arrange
        Guid firstProductId = Guid.NewGuid();
        Guid secondProductId = Guid.NewGuid();

        OrderMessageDto message = CreateOrderMessage(firstProductId, 10);
        OrderBodyDto order = message.Envelope.Body;

        order.OrderLines.Add(new OrderLineDto
        {
            LineNumber = 2,
            ProductId = secondProductId,
            Quantity = 10,
            Reserved = 0,
            Price = 100m,
            Discount = 0
        });

        order.OrderLineCount = 2;
        order.QuantityTotal = 20;
        order.TotalAmount = 2000m;

        StockReservation reservation = CreateReservation(message, 10, ReservationStatus.PartiallyFulfilled);

        reservation.Items.Add(new StockReservationItem
        {
            Id = Guid.NewGuid(),
            ReservationId = reservation.Id,
            InventoryItemId = Guid.NewGuid(),
            ProductId = secondProductId,
            LineNumber = 2,
            RequestedQuantity = 10,
            ReservedQuantity = 6
        });

        // Act
        OrderMessageDto result = _mapper.MapReservationResult(message, reservation, _senderId);

        // Assert
        Assert.Equal(ReservationStatus.PartiallyFulfilled, result.Envelope.Body.Status);
        Assert.Equal(2, result.Envelope.Body.OrderLineCount);
        Assert.Equal(2, result.Envelope.Body.OrderLines.Count);
        Assert.Equal(20, result.Envelope.Body.QuantityTotal);
        Assert.Equal(16, result.Envelope.Body.ReservedTotal);
        Assert.Equal(10, result.Envelope.Body.OrderLines[0].Reserved);
        Assert.Equal(6, result.Envelope.Body.OrderLines[1].Reserved);
        Assert.Equal(firstProductId, result.Envelope.Body.OrderLines[0].ProductId);
        Assert.Equal(secondProductId, result.Envelope.Body.OrderLines[1].ProductId);
    }

    [Fact]
    public void MapReservationResult_DuplicateProductIds_MatchesByLineNumber()
    {
        // Arrange
        Guid productId = Guid.NewGuid();

        OrderMessageDto message = CreateOrderMessage(productId, 6);
        OrderBodyDto order = message.Envelope.Body;

        order.OrderLines.Add(new OrderLineDto
        {
            LineNumber = 2,
            ProductId = productId,
            Quantity = 8,
            Reserved = 0,
            Price = 100m,
            Discount = 0
        });

        order.OrderLineCount = 2;
        order.QuantityTotal = 14;
        order.TotalAmount = 1400m;

        StockReservation reservation = CreateReservation(message, 6, ReservationStatus.PartiallyFulfilled);

        reservation.Items.Add(new StockReservationItem
        {
            Id = Guid.NewGuid(),
            ReservationId = reservation.Id,
            InventoryItemId = Guid.NewGuid(),
            ProductId = productId,
            LineNumber = 2,
            RequestedQuantity = 8,
            ReservedQuantity = 4
        });

        // Act
        OrderMessageDto result = _mapper.MapReservationResult(message, reservation, _senderId);

        // Assert
        Assert.Equal(10, result.Envelope.Body.ReservedTotal);
        Assert.Equal(6, result.Envelope.Body.OrderLines[0].Reserved);
        Assert.Equal(4, result.Envelope.Body.OrderLines[1].Reserved);
        Assert.Equal(productId, result.Envelope.Body.OrderLines[0].ProductId);
        Assert.Equal(productId, result.Envelope.Body.OrderLines[1].ProductId);
    }

    [Fact]
    public void MapReservationResult_SameReservation_ReturnsStableMessageIdentity()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 6, ReservationStatus.PartiallyFulfilled);

        // Act
        OrderMessageDto firstResult = _mapper.MapReservationResult(message, reservation, _senderId);
        OrderMessageDto secondResult = _mapper.MapReservationResult(message, reservation, _senderId);

        // Assert
        Assert.Equal(reservation.Id, firstResult.MessageId);
        Assert.Equal(firstResult.MessageId, secondResult.MessageId);
        Assert.NotEqual(message.MessageId, firstResult.MessageId);

        Assert.Equal(reservation.CreatedAt, firstResult.Envelope.Header.Timestamp);
        Assert.Equal(firstResult.Envelope.Header.Timestamp, secondResult.Envelope.Header.Timestamp);

        Assert.Equal(_senderId, firstResult.Envelope.Header.SenderId);
        Assert.Equal("System", firstResult.Envelope.Header.SenderType);
        Assert.Equal("ReservationResult", firstResult.Envelope.Header.MessageType);
        Assert.Equal(message.Envelope.Header.Version, firstResult.Envelope.Header.Version);

        Assert.Equal(message.Envelope.Body.OrderId, firstResult.Envelope.Body.OrderId);
    }

    [Fact]
    public void MapReservationResult_OriginalMessage_RemainsUnchanged()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 6, ReservationStatus.PartiallyFulfilled);

        // Act
        OrderMessageDto result = _mapper.MapReservationResult(message, reservation, _senderId);

        // Assert that the original reservation fields remain unchanged.
        Assert.Equal(ReservationStatus.Pending, message.Envelope.Body.Status);
        Assert.Equal(0, message.Envelope.Body.ReservedTotal);
        Assert.Equal(0, message.Envelope.Body.OrderLines[0].Reserved);
        Assert.Equal("Order", message.Envelope.Header.MessageType);

        // Verify that mutable objects are not shared between messages.
        Assert.NotSame(message, result);
        Assert.NotSame(message.Envelope, result.Envelope);
        Assert.NotSame(message.Envelope.Header, result.Envelope.Header);
        Assert.NotSame(message.Envelope.Body, result.Envelope.Body);
        Assert.NotSame(message.Envelope.Body.Customer, result.Envelope.Body.Customer);
        Assert.NotSame(message.Envelope.Body.Shipment, result.Envelope.Body.Shipment);
        Assert.NotSame(message.Envelope.Body.OrderLines, result.Envelope.Body.OrderLines);
        Assert.NotSame(message.Envelope.Body.OrderLines[0], result.Envelope.Body.OrderLines[0]);

        // Verify that unrelated order information is preserved.
        Assert.Equal(message.Envelope.Body.TotalAmount, result.Envelope.Body.TotalAmount);
        Assert.Equal(message.Envelope.Body.TotalDiscount, result.Envelope.Body.TotalDiscount);
        Assert.Equal(message.Envelope.Body.Customer.CustomerId, result.Envelope.Body.Customer.CustomerId);
        Assert.Equal(message.Envelope.Body.Shipment.Provider, result.Envelope.Body.Shipment.Provider);
        Assert.Equal(message.Envelope.Body.OrderLines[0].Price, result.Envelope.Body.OrderLines[0].Price);
        Assert.Equal(message.Envelope.Body.OrderLines[0].Discount, result.Envelope.Body.OrderLines[0].Discount);
    }

    [Fact]
    public void MapReservationResult_DifferentOrderId_ThrowsException()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 6, ReservationStatus.PartiallyFulfilled);

        // Simulate a reservation belonging to another order.
        reservation.OrderId = Guid.NewGuid();

        // Act and Assert
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            _mapper.MapReservationResult(message, reservation, _senderId));

        Assert.Equal("Reservation does not belong to the original order.", exception.Message);
    }

    [Fact]
    public void MapReservationResult_MissingMatchingReservationItem_ThrowsException()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 6, ReservationStatus.PartiallyFulfilled);

        // Keep the item count unchanged but invalidate the line number.
        foreach (StockReservationItem reservationItem in reservation.Items)
        {
            reservationItem.LineNumber = 2;
        }

        // Act and Assert
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            _mapper.MapReservationResult(message, reservation, _senderId));

        Assert.Equal("Reservation item for line 1 was not found.", exception.Message);
    }

    [Fact]
    public void MapReservationResult_DifferentProductId_ThrowsException()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 6, ReservationStatus.PartiallyFulfilled);

        // Simulate inconsistent product information.
        foreach (StockReservationItem reservationItem in reservation.Items)
        {
            reservationItem.ProductId = Guid.NewGuid();
        }

        // Act and Assert
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            _mapper.MapReservationResult(message, reservation, _senderId));

        Assert.Equal("Reservation item does not match order line 1.", exception.Message);
    }

    [Fact]
    public void MapReservationResult_DifferentRequestedQuantity_ThrowsException()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 6, ReservationStatus.PartiallyFulfilled);

        foreach (StockReservationItem reservationItem in reservation.Items)
        {
            reservationItem.RequestedQuantity = 15;
        }

        // Act and Assert
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            _mapper.MapReservationResult(message, reservation, _senderId));

        Assert.Equal("Reservation item does not match order line 1.", exception.Message);
    }

    [Fact]
    public void MapReservationResult_EmptySenderId_ThrowsException()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 6, ReservationStatus.PartiallyFulfilled);

        // Act and Assert
        ArgumentException exception = Assert.Throws<ArgumentException>(() =>
            _mapper.MapReservationResult(message, reservation, Guid.Empty));

        Assert.Equal("SenderId must not be empty.", exception.Message);
    }

    [Fact]
    public void MapReservationResult_PendingReservation_ThrowsException()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 0, ReservationStatus.Pending);

        // Act and Assert
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            _mapper.MapReservationResult(message, reservation, _senderId));

        Assert.Equal("Reservation does not have a final status.", exception.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MapReservationResult_MissingCustomerOrShipment_ThrowsException(bool removeCustomer)
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 6, ReservationStatus.PartiallyFulfilled);

        if (removeCustomer)
        {
            message.Envelope.Body.Customer = null!;
        }
        else
        {
            message.Envelope.Body.Shipment = null!;
        }

        // Act and Assert
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            _mapper.MapReservationResult(message, reservation, _senderId));

        Assert.Equal("Customer and shipment information must be present.", exception.Message);
    }

    [Fact]
    public void MapReservationResult_DifferentReservationItemCount_ThrowsException()
    {
        // Arrange
        Guid productId = Guid.NewGuid();
        OrderMessageDto message = CreateOrderMessage(productId, 10);
        StockReservation reservation = CreateReservation(message, 6, ReservationStatus.PartiallyFulfilled);

        // Simulate an incomplete reservation result.
        reservation.Items.Clear();

        // Act and Assert
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            _mapper.MapReservationResult(message, reservation, _senderId));

        Assert.Equal("Reservation item count does not match order line count.", exception.Message);
    }

    private OrderMessageDto CreateOrderMessage(Guid productId, int quantity)
    {
        // Create a reusable order message for mapper tests.
        return new OrderMessageDto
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
                        CustomerId = Guid.NewGuid(),
                        Name = "Test Customer",
                        Address = "Test Address 1",
                        PostalCode = "9000",
                        City = "Aalborg",
                        Email = "test@example.com",
                        Phone = "12345678"
                    },
                    Shipment = new ShipmentDto
                    {
                        Provider = Guid.NewGuid(),
                        ProviderName = "Test Provider",
                        Name = "Test Customer",
                        Address = "Test Address 1",
                        PostalCode = "9000",
                        City = "Aalborg",
                        Email = "test@example.com",
                        Phone = "12345678"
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
    }

    private StockReservation CreateReservation(OrderMessageDto message, int reservedQuantity, ReservationStatus status)
    {
        OrderBodyDto order = message.Envelope.Body;
        OrderLineDto orderLine = order.OrderLines[0];

        // Simulate a persisted reservation without using a database.
        StockReservation reservation = new StockReservation
        {
            Id = Guid.NewGuid(),
            OrderId = order.OrderId,
            Status = status,
            CreatedAt = DateTimeOffset.UtcNow
        };

        StockReservationItem reservationItem = new StockReservationItem
        {
            Id = Guid.NewGuid(),
            ReservationId = reservation.Id,
            InventoryItemId = Guid.NewGuid(),
            ProductId = orderLine.ProductId,
            LineNumber = orderLine.LineNumber,
            RequestedQuantity = orderLine.Quantity,
            ReservedQuantity = reservedQuantity
        };

        reservation.Items.Add(reservationItem);

        return reservation;
    }
}