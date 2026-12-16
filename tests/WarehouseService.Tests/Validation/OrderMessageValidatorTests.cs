using WarehouseService.DTOs;
using WarehouseService.Models;
using WarehouseService.Validation;

namespace WarehouseService.Tests.Validation;

public class OrderMessageValidatorTests
{
    private readonly OrderMessageValidator _validator =
        new OrderMessageValidator();

    // Creates a valid reservation request as a baseline
    // for both positive and negative test scenarios.
    private OrderMessageDto CreateValidOrderMessage()
    {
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
                    OrderLineCount = 2,
                    QuantityTotal = 20,
                    ReservedTotal = 0,
                    TotalAmount = 2000m,
                    TotalDiscount = 0m,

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
                            ProductId = Guid.NewGuid(),
                            Quantity = 10,
                            Reserved = 0,
                            Price = 100m,
                            Discount = 0m
                        },

                        new OrderLineDto
                        {
                            LineNumber = 2,
                            ProductId = Guid.NewGuid(),
                            Quantity = 10,
                            Reserved = 0,
                            Price = 100m,
                            Discount = 0m
                        }
                    }
                }
            }
        };
    }

    [Fact]
    public void Validate_ValidOrderMessage_ReturnsNoErrors()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_EmptyOrderId_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.OrderId = Guid.Empty;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "OrderId must not be empty.",
            errors);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    public void Validate_InvalidQuantity_ReturnsValidationError(
        int quantity)
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.OrderLines[0].Quantity = quantity;

        // Keep the total consistent to isolate quantity validation.
        message.Envelope.Body.QuantityTotal = quantity + 10;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "Quantity must be greater than zero on line 1.",
            errors);
    }

    [Fact]
    public void Validate_DuplicateLineNumbers_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        // Both order lines now have the same line number.
        message.Envelope.Body.OrderLines[1].LineNumber = 1;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("Duplicate line number: 1.", errors);
    }

    [Fact]
    public void Validate_IncorrectQuantityTotal_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        // The actual total quantity is 20.
        message.Envelope.Body.QuantityTotal = 25;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "QuantityTotal does not match the order lines.",
            errors);
    }

    [Fact]
    public void Validate_IncorrectOrderLineCount_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        // The message contains only two order lines.
        message.Envelope.Body.OrderLineCount = 3;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "OrderLineCount does not match the order lines.",
            errors);
    }

    [Fact]
    public void Validate_EmptyProductId_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.OrderLines[0].ProductId = Guid.Empty;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "ProductId is required on line 1.",
            errors);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_InvalidLineNumber_ReturnsValidationError(
    int lineNumber)
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.OrderLines[0].LineNumber = lineNumber;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "LineNumber must be greater than zero.",
            errors);
    }

    [Theory]
    [InlineData(ReservationStatus.Fulfilled)]
    [InlineData(ReservationStatus.PartiallyFulfilled)]
    [InlineData(ReservationStatus.Rejected)]
    [InlineData((ReservationStatus)0)]
    [InlineData((ReservationStatus)99)]
    public void Validate_InvalidReservationStatus_ReturnsValidationError(
    ReservationStatus status)
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.Status = status;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "Order status must be Pending.",
            errors);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(-1)]
    public void Validate_NonZeroReservedTotal_ReturnsValidationError(
    int reservedTotal)
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.ReservedTotal = reservedTotal;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "ReservedTotal must be zero.",
            errors);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(-1)]
    public void Validate_NonZeroReservedQuantity_ReturnsValidationError(
    int reserved)
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.OrderLines[0].Reserved = reserved;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "Reserved must be zero on line 1.",
            errors);
    }

    [Fact]
    public void Validate_EmptyOrderLines_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.OrderLines.Clear();
        message.Envelope.Body.OrderLineCount = 0;
        message.Envelope.Body.QuantityTotal = 0;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "The order must contain at least one order line.",
            errors);
    }

    [Fact]
    public void Validate_NullMessage_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto? message = null;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("Order message is required.", errors);
    }

    [Fact]
    public void Validate_EmptyMessageId_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.MessageId = Guid.Empty;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("MessageId must not be empty.", errors);
    }

    [Fact]
    public void Validate_NullEnvelope_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope = null!;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("Envelope is required.", errors);
    }

    [Fact]
    public void Validate_NullHeader_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Header = null!;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("Header is required.", errors);
    }

    [Fact]
    public void Validate_NullBody_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body = null!;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("Order body is required.", errors);
    }

    [Theory]
    [InlineData("2.0")]
    [InlineData("")]
    public void Validate_UnsupportedVersion_ReturnsValidationError(
    string version)
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Header.Version = version;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("Unsupported message version.", errors);
    }

    [Theory]
    [InlineData("Payment")]
    [InlineData("")]
    public void Validate_UnsupportedMessageType_ReturnsValidationError(
    string messageType)
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Header.MessageType = messageType;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("Unsupported message type.", errors);
    }

    [Fact]
    public void Validate_EmptySenderId_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Header.SenderId = Guid.Empty;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("SenderId must not be empty.", errors);
    }

    [Fact]
    public void Validate_MissingTimestamp_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Header.Timestamp = default;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("Timestamp is required.", errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_InvalidSenderType_ReturnsValidationError(
    string? senderType)
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Header.SenderType = senderType!;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("SenderType is required.", errors);
    }

    [Fact]
    public void Validate_NullOrderLines_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.OrderLines = null!;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "The order must contain at least one order line.",
            errors);
    }

    [Fact]
    public void Validate_NullOrderLine_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.OrderLines[0] = null!;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("Order lines must not be null.", errors);
    }

    [Fact]
    public void Validate_QuantityTotalExceedsIntMaxValue_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        // The actual total exceeds the maximum value of an int.
        message.Envelope.Body.OrderLines[0].Quantity = int.MaxValue;
        message.Envelope.Body.OrderLines[1].Quantity = 1;

        message.Envelope.Body.QuantityTotal = int.MinValue;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains(
            "QuantityTotal does not match the order lines.",
            errors);
    }

    [Fact]
    public void Validate_NullCustomer_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.Customer = null!;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("Customer is required.", errors);
    }

    [Fact]
    public void Validate_NullShipment_ReturnsValidationError()
    {
        // Arrange
        OrderMessageDto message = CreateValidOrderMessage();

        message.Envelope.Body.Shipment = null!;

        // Act
        List<string> errors = _validator.Validate(message);

        // Assert
        Assert.Contains("Shipment is required.", errors);
    }



}