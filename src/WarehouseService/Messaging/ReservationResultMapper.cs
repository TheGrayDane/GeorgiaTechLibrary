using WarehouseService.DTOs;
using WarehouseService.Models;

namespace WarehouseService.Messaging;

public class ReservationResultMapper
{




    private StockReservationItem FindReservationItem(StockReservation reservation, int lineNumber)
    {
        // Match the reservation item to the original order line.
        foreach (StockReservationItem reservationItem in reservation.Items)
        {
            if (reservationItem.LineNumber == lineNumber)
            {
                return reservationItem;
            }
        }

        // Prevent publishing an incomplete or inconsistent reservation result.
        throw new InvalidOperationException($"Reservation item for line {lineNumber} was not found.");
    }

    public OrderMessageDto MapReservationResult(OrderMessageDto originalMessage, StockReservation reservation, Guid senderId)
    {
        OrderBodyDto originalOrder = originalMessage.Envelope.Body;

        // Ensure that the reservation belongs to the original order.
        if (originalOrder.OrderId != reservation.OrderId)
        {
            throw new InvalidOperationException("Reservation does not belong to the original order.");
        }

        if (senderId == Guid.Empty)
        {
            throw new ArgumentException("SenderId must not be empty.");
        }

        // Only completed reservation results should be published.
        if (reservation.Status != ReservationStatus.Fulfilled &&
            reservation.Status != ReservationStatus.PartiallyFulfilled &&
            reservation.Status != ReservationStatus.Rejected)
        {
            throw new InvalidOperationException("Reservation does not have a final status.");
        }

        if (originalOrder.OrderLines.Count != reservation.Items.Count)
        {
            throw new InvalidOperationException("Reservation item count does not match order line count.");
        }

        if (originalOrder.Customer == null || originalOrder.Shipment == null)
        {
            throw new InvalidOperationException("Customer and shipment information must be present.");
        }

        List<OrderLineDto> mappedOrderLines = MapOrderLines(originalOrder, reservation);
        int totalReservedQuantity = CalculateReservedTotal(mappedOrderLines);

        // Preserve original order information and update reservation fields.
        OrderBodyDto mappedOrder = new OrderBodyDto
        {
            OrderId = originalOrder.OrderId,
            Status = reservation.Status,
            OrderLineCount = originalOrder.OrderLineCount,
            QuantityTotal = originalOrder.QuantityTotal,
            ReservedTotal = totalReservedQuantity,
            TotalAmount = originalOrder.TotalAmount,
            TotalDiscount = originalOrder.TotalDiscount,
            Customer = MapCustomer(originalOrder.Customer),
            Shipment = MapShipment(originalOrder.Shipment),
            OrderLines = mappedOrderLines
        };

        OrderEnvelopeDto mappedEnvelope = new OrderEnvelopeDto
        {
            Header = MapHeader(originalMessage.Envelope.Header, reservation, senderId),
            Body = mappedOrder
        };

        // Reuse the persisted reservation ID to maintain a stable result identity.
        OrderMessageDto resultMessage = new OrderMessageDto
        {
            MessageId = reservation.Id,
            Envelope = mappedEnvelope
        };

        return resultMessage;
    }

    private List<OrderLineDto> MapOrderLines(OrderBodyDto order, StockReservation reservation)
    {
        List<OrderLineDto> mappedOrderLines = new List<OrderLineDto>();

        foreach (OrderLineDto orderLine in order.OrderLines)
        {
            StockReservationItem reservationItem = FindReservationItem(reservation, orderLine.LineNumber);

            // Ensure that the reservation item matches the original order line.
            if (reservationItem.ProductId != orderLine.ProductId || reservationItem.RequestedQuantity != orderLine.Quantity)
            {
                throw new InvalidOperationException($"Reservation item does not match order line {orderLine.LineNumber}.");
            }

            // Create a new order line to avoid modifying the original message.
            OrderLineDto mappedOrderLine = new OrderLineDto
            {
                LineNumber = orderLine.LineNumber,
                ProductId = orderLine.ProductId,
                Quantity = orderLine.Quantity,
                Reserved = reservationItem.ReservedQuantity,
                Price = orderLine.Price,
                Discount = orderLine.Discount
            };

            mappedOrderLines.Add(mappedOrderLine);
        }

        return mappedOrderLines;
    }

    private int CalculateReservedTotal(List<OrderLineDto> orderLines)
    {
        int totalReservedQuantity = 0;

        // Calculate the total from the mapped reservation quantities.
        foreach (OrderLineDto orderLine in orderLines)
        {
            totalReservedQuantity += orderLine.Reserved;
        }

        return totalReservedQuantity;
    }
    private CustomerDto MapCustomer(CustomerDto customer)
    {
        // Preserve customer information without sharing the original object.
        return new CustomerDto
        {
            CustomerId = customer.CustomerId,
            Name = customer.Name,
            Address = customer.Address,
            PostalCode = customer.PostalCode,
            City = customer.City,
            Email = customer.Email,
            Phone = customer.Phone
        };
    }

    private ShipmentDto MapShipment(ShipmentDto shipment)
    {
        // Preserve shipment information without sharing the original object.
        return new ShipmentDto
        {
            Provider = shipment.Provider,
            ProviderName = shipment.ProviderName,
            Name = shipment.Name,
            Address = shipment.Address,
            PostalCode = shipment.PostalCode,
            City = shipment.City,
            Email = shipment.Email,
            Phone = shipment.Phone
        };
    }
    private OrderHeaderDto MapHeader(OrderHeaderDto originalHeader, StockReservation reservation, Guid senderId)
    {
        // Use the persisted timestamp to keep the result consistent on redelivery.
        return new OrderHeaderDto
        {
            Timestamp = reservation.CreatedAt,
            SenderId = senderId,
            SenderType = "System",
            MessageType = "ReservationResult",
            Version = originalHeader.Version
        };
    }

}