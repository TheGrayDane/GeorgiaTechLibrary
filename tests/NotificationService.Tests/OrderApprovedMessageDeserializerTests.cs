
using System.Text;
using System.Text.Json;
using NotificationService.Messaging;

namespace NotificationService.Tests;

public sealed class OrderApprovedMessageDeserializerTests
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
                orderId = OrderId,
                items = new[]
                {
                    new
                    {
                        productId = Guid.NewGuid(),
                        sellerId = SellerId,
                        quantity = 1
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

    // MD01
    [Fact]
    public void ValidJson_DeserializesToApprovedOrder()
    {
        var payload = CreatePayload();

        var result =
            OrderApprovedMessageDeserializer.Deserialize(payload);

        Assert.Equal(JsonMessageId, result.MessageId);
        Assert.Equal(OrderId, result.OrderId);
        Assert.Equal(SellerId, Assert.Single(result.SellerIds));
    }

    // MD02
    [Fact]
    public void TransportMessageIdWithoutJsonMessageId_IsAccepted()
    {
        var payload = CreatePayload(messageId: null);

        var result =
            OrderApprovedMessageDeserializer.Deserialize(
                payload,
                "transport-message-001");

        Assert.Equal(
            "transport-message-001",
            result.MessageId);
    }

    // MD03
    [Fact]
    public void MatchingMessageIds_AreAccepted()
    {
        var payload = CreatePayload();

        var result =
            OrderApprovedMessageDeserializer.Deserialize(
                payload,
                JsonMessageId);

        Assert.Equal(JsonMessageId, result.MessageId);
    }

    // MD04
    [Fact]
    public void ConflictingMessageIds_AreRejected()
    {
        var payload = CreatePayload();

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageDeserializer.Deserialize(
                payload,
                "different-message-id"));
    }

    // MD05
    [Fact]
    public void MissingMessageIds_AreRejected()
    {
        var payload = CreatePayload(messageId: null);

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageDeserializer.Deserialize(
                payload));
    }

    // MD06
    [Fact]
    public void EmptyPayload_IsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageDeserializer.Deserialize(
                ReadOnlyMemory<byte>.Empty));
    }

    // MD07
    [Fact]
    public void MalformedJson_IsRejected()
    {
        var payload = Encoding.UTF8.GetBytes(
            "{ invalid json");

        Assert.Throws<JsonException>(
            () => OrderApprovedMessageDeserializer.Deserialize(
                payload));
    }

    // MD08
    [Fact]
    public void NullJson_IsRejected()
    {
        var payload = Encoding.UTF8.GetBytes("null");

        Assert.Throws<JsonException>(
            () => OrderApprovedMessageDeserializer.Deserialize(
                payload));
    }

    // MD09
    [Fact]
    public void MissingEnvelope_IsRejected()
    {
        var payload = Encoding.UTF8.GetBytes(
            """
            {
                "messageId": "test-message-001"
            }
            """);

        Assert.Throws<JsonException>(
            () => OrderApprovedMessageDeserializer.Deserialize(
                payload));
    }

    // MD10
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

        Assert.Throws<JsonException>(
            () => OrderApprovedMessageDeserializer.Deserialize(
                payload));
    }

    // MD11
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

        Assert.Throws<JsonException>(
            () => OrderApprovedMessageDeserializer.Deserialize(
                payload));
    }

    // MD12
    [Fact]
    public void UnsupportedMessageType_IsRejected()
    {
        var payload = CreatePayload(
            messageType: "BookSold");

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageDeserializer.Deserialize(
                payload));
    }

    // MD13
    [Fact]
    public void UnsupportedVersion_IsRejected()
    {
        var payload = CreatePayload(version: "2.0");

        Assert.Throws<ArgumentException>(
            () => OrderApprovedMessageDeserializer.Deserialize(
                payload));
    }

    // MD14
    [Fact]
    public void InvalidGuidInJson_IsRejected()
    {
        var payload = CreatePayload();

        var json = Encoding.UTF8.GetString(payload)
            .Replace(
                OrderId.ToString(),
                "invalid-guid",
                StringComparison.Ordinal);

        Assert.Throws<JsonException>(
            () => OrderApprovedMessageDeserializer.Deserialize(
                Encoding.UTF8.GetBytes(json)));
    }
}
