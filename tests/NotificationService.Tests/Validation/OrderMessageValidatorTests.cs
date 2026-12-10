using NotificationService.DTOs;
using NotificationService.Validation;

namespace NotificationService.Tests.Validation;

public class OrderMessageValidatorTests
{
    private static OrderMessageDto CreateMessage()
    {
        return new OrderMessageDto
        {
            MessageId = "test-message-001",
            Envelope = new OrderEnvelopeDto
            {
                Header = new OrderHeaderDto
                {
                    Timestamp = DateTimeOffset.UtcNow,
                    SenderId = Guid.NewGuid(),
                    SenderType = "System",
                    MessageType = "OrderApproved",
                    Version = "1.0"
                },
                Body = new OrderBodyDto
                {
                    OrderId = Guid.NewGuid(),
                    OrderLines = new List<OrderLineDto>
                    {
                        new()
                        {
                            ProductId = Guid.NewGuid(),
                            SellerId = Guid.NewGuid(),
                            Quantity = 1,
                            Reserved = 1
                        }
                    }
                }
            }
        };
    }

    [Fact]
    public void ValidMessage_ReturnsApprovedOrder()
    {
        var message = CreateMessage();

        var result = OrderMessageValidator.Validate(message);

        Assert.Equal(message.MessageId, result.MessageId);
        Assert.Equal(message.Envelope!.Body!.OrderId, result.OrderId);
        Assert.Equal(
            message.Envelope.Body.OrderLines[0].SellerId,
            Assert.Single(result.SellerIds));
    }

    [Fact]
    public void MultipleOrderLines_ReturnUniqueSellers()
    {
        var message = CreateMessage();
        var sellerA = Guid.NewGuid();
        var sellerB = Guid.NewGuid();

        message.Envelope!.Body!.OrderLines = new List<OrderLineDto>
        {
            new()
            {
                ProductId = Guid.NewGuid(),
                SellerId = sellerA,
                Quantity = 1,
                Reserved = 1
            },
            new()
            {
                ProductId = Guid.NewGuid(),
                SellerId = sellerA,
                Quantity = 2,
                Reserved = 2
            },
            new()
            {
                ProductId = Guid.NewGuid(),
                SellerId = sellerB,
                Quantity = 1,
                Reserved = 1
            }
        };

        var result = OrderMessageValidator.Validate(message);

        Assert.Equal(2, result.SellerIds.Count);
        Assert.Contains(sellerA, result.SellerIds);
        Assert.Contains(sellerB, result.SellerIds);
    }

    [Fact]
    public void PartialReservation_ReturnsOnlyRelevantSellers()
    {
        var message = CreateMessage();
        var sellerA = Guid.NewGuid();
        var sellerB = Guid.NewGuid();

        message.Envelope!.Body!.OrderLines = new List<OrderLineDto>
        {
            new()
            {
                ProductId = Guid.NewGuid(),
                SellerId = sellerA,
                Quantity = 3,
                Reserved = 1
            },
            new()
            {
                ProductId = Guid.NewGuid(),
                SellerId = sellerB,
                Quantity = 2,
                Reserved = 0
            },
            new()
            {
                ProductId = Guid.NewGuid(),
                SellerId = Guid.Empty,
                Quantity = 1,
                Reserved = 0
            }
        };

        var result = OrderMessageValidator.Validate(message);

        Assert.Equal(sellerA, Assert.Single(result.SellerIds));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void InvalidReservedQuantity_IsRejected(int reserved)
    {
        var message = CreateMessage();
        message.Envelope!.Body!.OrderLines[0].Reserved = reserved;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void NoReservedItems_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope!.Body!.OrderLines[0].Reserved = 0;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void InvalidMessageId_IsRejected(string? messageId)
    {
        var message = CreateMessage();
        message.MessageId = messageId!;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void TooLongMessageId_IsRejected()
    {
        var message = CreateMessage();
        message.MessageId = new string('a', 256);

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Theory]
    [InlineData("OrderCreated")]
    [InlineData("BookSold")]
    [InlineData("PaymentRejected")]
    [InlineData("")]
    public void UnsupportedMessageType_IsRejected(string messageType)
    {
        var message = CreateMessage();
        message.Envelope!.Header!.MessageType = messageType;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Theory]
    [InlineData("2.0")]
    [InlineData("0.9")]
    [InlineData("")]
    public void UnsupportedVersion_IsRejected(string version)
    {
        var message = CreateMessage();
        message.Envelope!.Header!.Version = version;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void EmptyOrderId_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope!.Body!.OrderId = Guid.Empty;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void EmptySenderId_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope!.Header!.SenderId = Guid.Empty;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void MissingTimestamp_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope!.Header!.Timestamp = default;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingSenderType_IsRejected(string senderType)
    {
        var message = CreateMessage();
        message.Envelope!.Header!.SenderType = senderType;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void EmptyOrderLines_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope!.Body!.OrderLines.Clear();

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void EmptyProductId_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope!.Body!.OrderLines[0].ProductId = Guid.Empty;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void EmptySellerId_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope!.Body!.OrderLines[0].SellerId = Guid.Empty;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidQuantity_IsRejected(int quantity)
    {
        var message = CreateMessage();
        message.Envelope!.Body!.OrderLines[0].Quantity = quantity;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void MissingEnvelope_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope = null;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void MissingHeader_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope!.Header = null;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void MissingBody_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope!.Body = null;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void NullOrderLine_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope!.Body!.OrderLines[0] = null!;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void NullOrderLines_IsRejected()
    {
        var message = CreateMessage();
        message.Envelope!.Body!.OrderLines = null!;

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Validate(message));
    }

    [Fact]
    public void NullMessage_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(
            () => OrderMessageValidator.Validate(null!));
    }
}