using System.Text.Json.Serialization;
using WarehouseService.Models;

namespace WarehouseService.DTOs;

public class OrderBodyDto
{
    // Links the reservation to the original order
    // and supports idempotent order processing.
    [JsonPropertyName("ordreid")]
    public Guid OrderId { get; set; }

    // Represents the overall outcome of the stock reservation.
    [JsonPropertyName("status")]
    public ReservationStatus Status { get; set; }

    // Supports validation of the received order lines.
    [JsonPropertyName("orderlinecount")]
    public int OrderLineCount { get; set; }

    // Represents the total quantity requested by the customer.
    [JsonPropertyName("quantitytotal")]
    public int QuantityTotal { get; set; }

    // Represents the total quantity successfully reserved.
    [JsonPropertyName("reservedtotal")]
    public int ReservedTotal { get; set; }

    // Decimal is used to preserve monetary precision.
    [JsonPropertyName("totalamount")]
    public decimal TotalAmount { get; set; }

    [JsonPropertyName("totaldiscount")]
    public decimal TotalDiscount { get; set; }

    // Preserves customer information in the shared message contract.
    [JsonPropertyName("customer")]
    public CustomerDto Customer { get; set; } = null!;

    // Preserves shipment information in the shared message contract.
    [JsonPropertyName("shipment")]
    public ShipmentDto Shipment { get; set; } = null!;

    // Contains the individual order lines to be processed.
    [JsonPropertyName("ordrelines")]
    public List<OrderLineDto> OrderLines { get; set; } = new();
}