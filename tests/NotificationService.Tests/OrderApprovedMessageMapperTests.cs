
using NotificationService.Messaging;
using NotificationService.Messaging.Contracts;

namespace NotificationService.Tests;

public sealed class OrderApprovedMessageMapperTests
{
    private static ReceivedMessage<OrderApprovedBody> CreateMessage(
        string? messageId = "test-message-001",
        string messageType = "OrderApproved",
        string version = "1.0",
        Guid? orderId = null,
        Guid? senderId = null,
        DateTimeOffset? timestamp = null,
        string senderType = "System",
        IReadOnlyCollection<OrderApprovedItem>? items = null)
    {
        return new ReceivedMessage<OrderApprovedBody>
        {
            MessageId = messageId!,
            Envelope = new MessageEnvelope<OrderApprovedBody>
            {
                Header = new MessageHeader
                {
                    Timestamp = timestamp ?? DateTimeOffset.UtcNow,
                    SenderId = senderId ?? Guid.NewGuid(),
                    SenderType = senderType,
                    MessageType = messageType,
                    Version = version
                },
                Body = new OrderApprovedBody
                {
                    OrderId = orderId ?? Guid.NewGuid(),
                    Items = items ?? new[]
                    {
                        new OrderApprovedItem
                        {
                            ProductId = Guid.NewGuid(),
                            SellerId = Guid.NewGuid(),
                            Quantity = 1
                        }
                    }
                }
            }
        };
    }

    // MM01
    [Fact]
    public void ValidMessage_MapsToApprovedOrder()
    {
        var message = CreateMessage();

        var result = OrderApprovedMessageMapper.Map(message);

        Assert.Equal(message.MessageId, result.MessageId);
        Assert.Equal(message.Envelope.Body.OrderId, result.OrderId);

        var expectedSeller = message.Envelope.Body.Items
            .Single()
            .SellerId;

        Assert.Equal(expectedSeller, Assert.Single(result.SellerIds));
    }

    // MM02
    [Fact]
    public void MultipleItemsWithSameSeller_MapsUniqueSellers()
    {
        var sellerA = Guid.NewGuid();
        var sellerB = Guid.NewGuid();

        var message = CreateMessage(
            items: new[]
            {
                new OrderApprovedItem
                {
                    ProductId = Guid.NewGuid(),
                    SellerId = sellerA,
                    Quantity = 1
                },
                new OrderApprovedItem
                {
                    ProductId = Guid.NewGuid(),
                    SellerId = sellerA,
                    Quantity = 2
                },
                new OrderApprovedItem
                {
                    ProductId = Guid.NewGuid(),
                    SellerId = sellerB,
                    Quantity = 1
                }
            });

        var result = OrderApprovedMessageMapper.Map(message);

        Assert.Equal(2, result.SellerIds.Count);

        Assert.Contains(sellerA, result.SellerIds);
        Assert.Contains(sellerB, result.SellerIds);
    }

    // MM03
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void InvalidMessageId_IsRejected(string? messageId)
    {
        var message = CreateMessage(messageId: messageId);

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    [Fact]
    public void TooLongMessageId_IsRejected()
    {
        var message = CreateMessage(
            messageId: new string('a', 256));

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM04
    [Theory]
    [InlineData("OrderCreated")]
    [InlineData("BookSold")]
    [InlineData("PaymentRejected")]
    [InlineData("")]
    public void UnsupportedMessageType_IsRejected(string messageType)
    {
        var message = CreateMessage(messageType: messageType);

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM05
    [Theory]
    [InlineData("2.0")]
    [InlineData("0.9")]
    [InlineData("")]
    public void UnsupportedVersion_IsRejected(string version)
    {
        var message = CreateMessage(version: version);

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM06
    [Fact]
    public void EmptyOrderId_IsRejected()
    {
        var message = CreateMessage(orderId: Guid.Empty);

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM07
    [Fact]
    public void EmptySenderId_IsRejected()
    {
        var message = CreateMessage(senderId: Guid.Empty);

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM08
    [Fact]
    public void MissingTimestamp_IsRejected()
    {
        var message = CreateMessage(
            timestamp: default(DateTimeOffset));

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM09
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingSenderType_IsRejected(string senderType)
    {
        var message = CreateMessage(senderType: senderType);

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM10
    [Fact]
    public void EmptyItems_IsRejected()
    {
        var message = CreateMessage(
            items: Array.Empty<OrderApprovedItem>());

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM11
    [Fact]
    public void EmptyProductId_IsRejected()
    {
        var message = CreateMessage(
            items: new[]
            {
                new OrderApprovedItem
                {
                    ProductId = Guid.Empty,
                    SellerId = Guid.NewGuid(),
                    Quantity = 1
                }
            });

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM12
    [Fact]
    public void EmptySellerId_IsRejected()
    {
        var message = CreateMessage(
            items: new[]
            {
                new OrderApprovedItem
                {
                    ProductId = Guid.NewGuid(),
                    SellerId = Guid.Empty,
                    Quantity = 1
                }
            });

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM13
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidQuantity_IsRejected(int quantity)
    {
        var message = CreateMessage(
            items: new[]
            {
                new OrderApprovedItem
                {
                    ProductId = Guid.NewGuid(),
                    SellerId = Guid.NewGuid(),
                    Quantity = quantity
                }
            });

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM14
    [Fact]
    public void MissingEnvelope_IsRejected()
    {
        var message = new ReceivedMessage<OrderApprovedBody>
        {
            MessageId = "test-message-001",
            Envelope = null!
        };

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM15
    [Fact]
    public void MissingHeader_IsRejected()
    {
        var message = new ReceivedMessage<OrderApprovedBody>
        {
            MessageId = "test-message-001",
            Envelope = new MessageEnvelope<OrderApprovedBody>
            {
                Header = null!,
                Body = new OrderApprovedBody()
            }
        };

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM16
    [Fact]
    public void MissingBody_IsRejected()
    {
        var message = new ReceivedMessage<OrderApprovedBody>
        {
            MessageId = "test-message-001",
            Envelope = new MessageEnvelope<OrderApprovedBody>
            {
                Header = CreateMessage().Envelope.Header,
                Body = null!
            }
        };

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM17
    [Fact]
    public void NullItem_IsRejected()
    {
        var message = CreateMessage(
            items: new OrderApprovedItem[] { null! });

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM18
    [Fact]
    public void NullItems_IsRejected()
    {
        var message = new ReceivedMessage<OrderApprovedBody>
        {
            MessageId = "test-message-001",
            Envelope = new MessageEnvelope<OrderApprovedBody>
            {
                Header = CreateMessage().Envelope.Header,
                Body = new OrderApprovedBody
                {
                    OrderId = Guid.NewGuid(),
                    Items = null!
                }
            }
        };

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageMapper.Map(message));
    }

    // MM19
    [Fact]
    public void NullMessage_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(
            () => OrderApprovedMessageMapper.Map(null!));
    }
}
