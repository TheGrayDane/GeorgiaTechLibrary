using WarehouseService.DTOs;
using WarehouseService.Models;

namespace WarehouseService.Validation;

public class OrderMessageValidator
{
    public List<string> Validate(OrderMessageDto? message)
    {
        List<string> errors = new List<string>();

        // Reject missing messages before accessing their properties.
        if (message == null)
        {
            errors.Add("Order message is required.");
            return errors;
        }

        if (message.MessageId == Guid.Empty)
        {
            errors.Add("MessageId must not be empty.");
        }

        // Prevent access to missing nested objects.
        if (message.Envelope == null)
        {
            errors.Add("Envelope is required.");
            return errors;
        }

        ValidateHeader(message.Envelope.Header, errors);
        ValidateBody(message.Envelope.Body, errors);

        return errors;
    }

    private void ValidateHeader(
        OrderHeaderDto? header,
        List<string> errors)
    {
        if (header == null)
        {
            errors.Add("Header is required.");
            return;
        }

        // Only process supported versions of the message contract.
        if (header.Version != "1.0")
        {
            errors.Add("Unsupported message version.");
        }

        if (header.SenderId == Guid.Empty)
        {
            errors.Add("SenderId must not be empty.");
        }

        if (header.Timestamp == default)
        {
            errors.Add("Timestamp is required.");
        }

        if (string.IsNullOrWhiteSpace(header.SenderType))
        {
            errors.Add("SenderType is required.");
        }

        if (header.MessageType != "Order")
        {
            errors.Add("Unsupported message type.");
        }
    }

    private void ValidateBody(
        OrderBodyDto? body,
        List<string> errors)
    {
        if (body == null)
        {
            errors.Add("Order body is required.");
            return;
        }

        // Ensure that the information required by the result mapper is present.
        if (body.Customer == null)
        {
            errors.Add("Customer is required.");
        }

        if (body.Shipment == null)
        {
            errors.Add("Shipment is required.");
        }

        if (body.OrderId == Guid.Empty)
        {
            errors.Add("OrderId must not be empty.");
        }

        // Only unprocessed reservation requests are accepted.
        if (body.Status != ReservationStatus.Pending)
        {
            errors.Add("Order status must be Pending.");
        }

        if (body.ReservedTotal != 0)
        {
            errors.Add("ReservedTotal must be zero.");
        }

        if (body.OrderLines == null || body.OrderLines.Count == 0)
        {
            errors.Add("The order must contain at least one order line.");
            return;
        }

        // Verify that the declared line count matches the actual list.
        if (body.OrderLineCount != body.OrderLines.Count)
        {
            errors.Add("OrderLineCount does not match the order lines.");
        }

        ValidateOrderLines(body, errors);
    }

    private void ValidateOrderLines(
        OrderBodyDto body,
        List<string> errors)
    {
        // Track line numbers to prevent duplicate order lines.
        HashSet<int> lineNumbers = new HashSet<int>();

        // Use long to prevent integer overflow when summing quantities.
        long calculatedQuantityTotal = 0;

        foreach (OrderLineDto? orderLine in body.OrderLines)
        {
            if (orderLine == null)
            {
                errors.Add("Order lines must not be null.");
                continue;
            }

            ValidateOrderLine(orderLine, errors);

            if (!lineNumbers.Add(orderLine.LineNumber))
            {
                errors.Add(
                    $"Duplicate line number: {orderLine.LineNumber}.");
            }

            calculatedQuantityTotal += orderLine.Quantity;
        }

        // Do not trust totals supplied by another service.
        if (body.QuantityTotal != calculatedQuantityTotal)
        {
            errors.Add("QuantityTotal does not match the order lines.");
        }
    }

    private void ValidateOrderLine(
        OrderLineDto orderLine,
        List<string> errors)
    {
        if (orderLine.LineNumber <= 0)
        {
            errors.Add("LineNumber must be greater than zero.");
        }

        if (orderLine.ProductId == Guid.Empty)
        {
            errors.Add(
                $"ProductId is required on line {orderLine.LineNumber}.");
        }

        // Prevent invalid quantities from affecting inventory.
        if (orderLine.Quantity <= 0)
        {
            errors.Add(
                $"Quantity must be greater than zero on line {orderLine.LineNumber}.");
        }

        // Incoming requests must not contain reservation results.
        if (orderLine.Reserved != 0)
        {
            errors.Add(
                $"Reserved must be zero on line {orderLine.LineNumber}.");
        }
    }
}