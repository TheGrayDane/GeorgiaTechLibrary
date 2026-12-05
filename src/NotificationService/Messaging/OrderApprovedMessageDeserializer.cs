
using System.Text.Json;
using NotificationService.Messaging.Contracts;
using NotificationService.Models;

namespace NotificationService.Messaging;

public static class OrderApprovedMessageDeserializer
{
    private static readonly JsonSerializerOptions SerializerOptions =
        new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            MaxDepth = 32
        };

    public static ApprovedOrder Deserialize(
        ReadOnlyMemory<byte> payload,
        string? transportMessageId = null)
    {
        if (payload.IsEmpty)
        {
            throw new ArgumentException(
                "Message payload is empty.");
        }

        // Deserialize the incoming JSON message.
        var message = JsonSerializer.Deserialize<
            ReceivedMessage<OrderApprovedBody>>(
                payload.Span,
                SerializerOptions);

        if (message is null)
        {
            throw new JsonException(
                "Message could not be deserialized.");
        }

        // Resolve MessageId from the transport or JSON.
        var jsonMessageId = message.MessageId;

        if (!string.IsNullOrWhiteSpace(transportMessageId)
            && !string.IsNullOrWhiteSpace(jsonMessageId)
            && !string.Equals(
                transportMessageId,
                jsonMessageId,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Transport and JSON MessageIds do not match.");
        }

        var resolvedMessageId =
            !string.IsNullOrWhiteSpace(transportMessageId)
                ? transportMessageId
                : jsonMessageId;

        var resolvedMessage =
            new ReceivedMessage<OrderApprovedBody>
            {
                MessageId = resolvedMessageId,
                Envelope = message.Envelope
            };

        // Validate and map to the internal business model.
        return OrderApprovedMessageMapper.Map(
            resolvedMessage);
    }
}
