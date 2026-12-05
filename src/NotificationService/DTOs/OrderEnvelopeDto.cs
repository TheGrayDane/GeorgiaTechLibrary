using System.Text.Json.Serialization;

namespace NotificationService.DTOs;

public class OrderEnvelopeDto
{
    [JsonPropertyName("header")]
    public OrderHeaderDto? Header { get; set; }

    [JsonPropertyName("body")]
    public OrderBodyDto? Body { get; set; }
}