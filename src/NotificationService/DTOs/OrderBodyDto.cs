using System.Text.Json.Serialization;

namespace NotificationService.DTOs;

public class OrderBodyDto
{
    [JsonPropertyName("ordreid")]
    public Guid OrderId { get; set; }

    [JsonPropertyName("ordrelines")]
    public List<OrderLineDto> OrderLines { get; set; } = new();
}