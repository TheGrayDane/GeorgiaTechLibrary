using System.Text.Json.Serialization;

namespace WarehouseService.DTOs;

public class OrderMessageDto
{
    // Identifies the individual message and supports
    // tracking across distributed services.
    [JsonPropertyName("messageId")]
    public Guid MessageId { get; set; }

    // Groups message metadata and business data
    // according to the shared message contract.
    [JsonPropertyName("envelope")]
    public OrderEnvelopeDto Envelope { get; set; } = null!;
}