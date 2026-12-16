using System.Text.Json;
using NotificationService.DTOs;
using NotificationService.Models;

namespace NotificationService.Validation;

public static class OrderMessageValidator
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        MaxDepth = 32
    };

    public static ApprovedOrder Deserialize(
        ReadOnlyMemory<byte> payload,
        string? transportMessageId = null)
    {
        if (payload.IsEmpty)
            throw new ArgumentException("Message payload is empty.");

        var message = JsonSerializer.Deserialize<OrderMessageDto>(
            payload.Span, SerializerOptions);

        if (message is null)
            throw new JsonException("Message could not be deserialized.");

        if (!string.IsNullOrWhiteSpace(transportMessageId)
            && !string.IsNullOrWhiteSpace(message.MessageId)
            && message.MessageId != transportMessageId)
        {
            throw new ArgumentException(
                "Transport and JSON MessageIds do not match.");
        }

        if (!string.IsNullOrWhiteSpace(transportMessageId))
            message.MessageId = transportMessageId;

        return Validate(message);
    }

    public static ApprovedOrder Validate(OrderMessageDto message)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (string.IsNullOrWhiteSpace(message.MessageId)
            || message.MessageId.Length > 255)
        {
            throw new ArgumentException("Invalid MessageId.");
        }

        var envelope = message.Envelope
            ?? throw new ArgumentException("Message envelope is missing.");

        var header = envelope.Header
            ?? throw new ArgumentException("Message header is missing.");

        var body = envelope.Body
            ?? throw new ArgumentException("Message body is missing.");

        if (header.Timestamp == default)
            throw new ArgumentException("Invalid message timestamp.");

        if (header.SenderId == Guid.Empty)
            throw new ArgumentException("Invalid SenderId.");

        if (string.IsNullOrWhiteSpace(header.SenderType))
            throw new ArgumentException("SenderType is missing.");

        if (header.MessageType != "OrderApproved")
            throw new ArgumentException("Unsupported message type.");

        if (header.Version != "1.0")
            throw new ArgumentException("Unsupported message version.");

        if (body.OrderId == Guid.Empty)
            throw new ArgumentException("Invalid OrderId.");

        if (body.OrderLines is null || body.OrderLines.Count == 0)
            throw new ArgumentException("Order lines are missing.");

        foreach (var line in body.OrderLines)
        {
            if (line is null)
                throw new ArgumentException("Order line is missing.");

            if (line.ProductId == Guid.Empty)
                throw new ArgumentException("Invalid ProductId.");

            if (line.Quantity <= 0)
                throw new ArgumentException("Invalid item quantity.");

            if (line.Reserved < 0 || line.Reserved > line.Quantity)
                throw new ArgumentException("Invalid reserved quantity.");

            if (line.Reserved > 0 && line.SellerId == Guid.Empty)
                throw new ArgumentException("Invalid SellerId.");
        }

        var sellerIds = body.OrderLines
            .Where(line => line.Reserved > 0)
            .Select(line => line.SellerId)
            .Distinct()
            .OrderBy(id => id)
            .ToArray();

        if (sellerIds.Length == 0)
            throw new ArgumentException("No reserved items in approved order.");

        return new ApprovedOrder(
            message.MessageId,
            body.OrderId,
            sellerIds);
    }
}