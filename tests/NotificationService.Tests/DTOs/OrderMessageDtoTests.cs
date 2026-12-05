using System.Text;
using System.Text.Json;
using NotificationService.Validation;

namespace NotificationService.Tests.DTOs;

public class OrderMessageDtoTests
{
    private const string JsonMessageId = "test-message-001";

    private static readonly Guid OrderId =
        Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid SellerId =
        Guid.Parse("44444444-4444-4444-4444-444444444444");

    private static byte[] CreatePayload(
        string? messageId = JsonMessageId,
        string messageType = "OrderApproved",
        string version = "1.0")
    {
        var envelope = new
        {
            header = new
            {
                timestamp = DateTimeOffset.UtcNow,
                senderId = Guid.NewGuid(),
                senderType = "System",
                messageType,
                version
            },
            body = new
            {
                ordreid = OrderId,
                status = 3,
                orderlinecount = 1,
                quantitytotal = 1,
                reservedtotal = 1,
                totalamount = 100,
                totaldiscount = 0,
                ordrelines = new[]
                {
                    new
                    {
                        linenumber = 1,
                        productid = Guid.NewGuid(),
                        sellerid = SellerId,
                        quantity = 1,
                        reserved = 1,
                        price = 100,
                        discount = 0
                    }
                }
            }
        };

        if (messageId is null)
        {
            return JsonSerializer.SerializeToUtf8Bytes(
                new { envelope });
        }

        return JsonSerializer.SerializeToUtf8Bytes(
            new { messageId, envelope });
    }

    [Fact]
    public void ValidJson_DeserializesToApprovedOrder()
    {
        var result = OrderMessageValidator.Deserialize(
            CreatePayload());

        Assert.Equal(JsonMessageId, result.MessageId);
        Assert.Equal(OrderId, result.OrderId);
        Assert.Equal(SellerId, Assert.Single(result.SellerIds));
    }

    [Fact]
    public void TransportMessageIdWithoutJsonMessageId_IsAccepted()
    {
        var result = OrderMessageValidator.Deserialize(
            CreatePayload(messageId: null),
            "transport-message-001");

        Assert.Equal("transport-message-001", result.MessageId);
    }

    [Fact]
    public void MatchingMessageIds_AreAccepted()
    {
        var result = OrderMessageValidator.Deserialize(
            CreatePayload(), JsonMessageId);

        Assert.Equal(JsonMessageId, result.MessageId);
    }

    [Fact]
    public void ConflictingMessageIds_AreRejected()
    {
        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Deserialize(
                CreatePayload(), "different-message-id"));
    }

    [Fact]
    public void MissingMessageIds_AreRejected()
    {
        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Deserialize(
                CreatePayload(messageId: null)));
    }

    [Fact]
    public void EmptyPayload_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Deserialize(
                ReadOnlyMemory<byte>.Empty));
    }

    [Fact]
    public void MalformedJson_IsRejected()
    {
        var payload = Encoding.UTF8.GetBytes("{ invalid json");

        Assert.Throws<JsonException>(
            () => OrderMessageValidator.Deserialize(payload));
    }

    [Fact]
    public void NullJson_IsRejected()
    {
        var payload = Encoding.UTF8.GetBytes("null");

        Assert.Throws<JsonException>(
            () => OrderMessageValidator.Deserialize(payload));
    }

    [Fact]
    public void MissingEnvelope_IsRejected()
    {
        var payload = Encoding.UTF8.GetBytes(
            """
            {
                "messageId": "test-message-001"
            }
            """);

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Deserialize(payload));
    }

    [Fact]
    public void MissingHeader_IsRejected()
    {
        var payload = Encoding.UTF8.GetBytes(
            """
            {
                "messageId": "test-message-001",
                "envelope": {
                    "body": {}
                }
            }
            """);

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Deserialize(payload));
    }

    [Fact]
    public void MissingBody_IsRejected()
    {
        var payload = Encoding.UTF8.GetBytes(
            """
            {
                "messageId": "test-message-001",
                "envelope": {
                    "header": {}
                }
            }
            """);

        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Deserialize(payload));
    }

    [Fact]
    public void UnsupportedMessageType_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Deserialize(
                CreatePayload(messageType: "BookSold")));
    }

    [Fact]
    public void UnsupportedVersion_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => OrderMessageValidator.Deserialize(
                CreatePayload(version: "2.0")));
    }

    [Fact]
    public void InvalidGuidInJson_IsRejected()
    {
        var json = Encoding.UTF8.GetString(CreatePayload())
            .Replace(
                OrderId.ToString(),
                "invalid-guid",
                StringComparison.Ordinal);

        Assert.Throws<JsonException>(
            () => OrderMessageValidator.Deserialize(
                Encoding.UTF8.GetBytes(json)));
    }
}