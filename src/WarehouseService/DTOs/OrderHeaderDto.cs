using System.Text.Json.Serialization;

namespace WarehouseService.DTOs;

public class OrderHeaderDto
{
    // Records when the message was created to support
    // tracing and troubleshooting across services.
    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; set; }

    // Identifies the sender of the message.
    [JsonPropertyName("senderId")]
    public Guid SenderId { get; set; }

    // Describes the category of the sender.
    [JsonPropertyName("senderType")]
    public string SenderType { get; set; } = string.Empty;

    // Allows consumers to identify the type of message
    // before processing its business data.
    [JsonPropertyName("messageType")]
    public string MessageType { get; set; } = string.Empty;

    // Supports versioning of the shared message contract
    // as the distributed system evolves.
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;
}