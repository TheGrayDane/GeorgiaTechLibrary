
using NotificationService.Messaging.Contracts;
using NotificationService.Models;

namespace NotificationService.Messaging;

public static class OrderApprovedMessageMapper
{
    public const string SupportedMessageType = "OrderApproved";

    public const string SupportedVersion = "1.0";

    public static ApprovedOrder Map(
        ReceivedMessage<OrderApprovedBody> message)
    {
        ArgumentNullException.ThrowIfNull(message);

        // Validate message metadata.
        if (string.IsNullOrWhiteSpace(message.MessageId)
            || message.MessageId.Length > 255)
        {
            throw new ArgumentException(
                "Invalid MessageId.");
        }

        if (message.Envelope is null)
        {
            throw new ArgumentException(
                "Message envelope is missing.");
        }

        var header = message.Envelope.Header;
        var body = message.Envelope.Body;

        // Validate the envelope header.
        if (header is null)
        {
            throw new ArgumentException(
                "Message header is missing.");
        }

        if (header.Timestamp == default)
        {
            throw new ArgumentException(
                "Invalid message timestamp.");
        }

        if (header.SenderId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid SenderId.");
        }

        if (string.IsNullOrWhiteSpace(header.SenderType))
        {
            throw new ArgumentException(
                "SenderType is missing.");
        }

        if (!string.Equals(
                header.MessageType,
                SupportedMessageType,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Unsupported message type.");
        }

        if (!string.Equals(
                header.Version,
                SupportedVersion,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Unsupported message version.");
        }

        // Validate the message body.
        if (body is null)
        {
            throw new ArgumentException(
                "Message body is missing.");
        }

        if (body.OrderId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid OrderId.");
        }

        if (body.Items is null || body.Items.Count == 0)
        {
            throw new ArgumentException(
                "Order items are missing.");
        }

        foreach (var item in body.Items)
        {
            if (item is null)
            {
                throw new ArgumentException(
                    "Order item is missing.");
            }

            if (item.ProductId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Invalid ProductId.");
            }

            if (item.SellerId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Invalid SellerId.");
            }

            if (item.Quantity <= 0)
            {
                throw new ArgumentException(
                    "Invalid item quantity.");
            }
        }

        // Extract unique sellers from the order items.
        var sellerIds = body.Items
            .Select(item => item.SellerId)
            .Distinct()
            .OrderBy(id => id)
            .ToArray();

        // Map the external message to the internal model.
        return new ApprovedOrder(
            message.MessageId,
            body.OrderId,
            sellerIds);
    }
}
