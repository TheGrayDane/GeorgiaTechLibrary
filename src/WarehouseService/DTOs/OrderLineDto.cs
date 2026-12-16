using System.Text.Json.Serialization;

namespace WarehouseService.DTOs;

public class OrderLineDto
{
    // Preserves the identity of the original order line,
    // even when multiple lines reference the same product.
    [JsonPropertyName("linenumber")]
    public int LineNumber { get; set; }

    // Identifies the product in the warehouse inventory.
    [JsonPropertyName("productid")]
    public Guid ProductId { get; set; }

    // Represents the quantity requested by the customer.
    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }

    // Represents the quantity successfully reserved,
    // allowing partial stock reservations.
    [JsonPropertyName("reserved")]
    public int Reserved { get; set; }

    // Preserves monetary information in the shared message contract.
    [JsonPropertyName("price")]
    public decimal Price { get; set; }

    [JsonPropertyName("discount")]
    public decimal Discount { get; set; }
}