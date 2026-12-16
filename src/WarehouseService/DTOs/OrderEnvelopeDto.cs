using System.Text.Json.Serialization;

namespace WarehouseService.DTOs;

public class OrderEnvelopeDto
{
    // Separates message metadata from business data,
    // allowing services to identify and process messages.
    [JsonPropertyName("header")]
    public OrderHeaderDto Header { get; set; } = null!;

    // Contains the order data required for business processing.
    [JsonPropertyName("body")]
    public OrderBodyDto Body { get; set; } = null!;
}