using System.Text.Json.Serialization;

namespace NotificationService.DTOs;

public class OrderMessageDto
{
    [JsonPropertyName("messageId")]
    public string MessageId { get; set; } = string.Empty;

    [JsonPropertyName("envelope")]
    public OrderEnvelopeDto? Envelope { get; set; }
}