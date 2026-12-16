using System.Text.Json.Serialization;

namespace NotificationService.DTOs;

public class OrderLineDto
{
    [JsonPropertyName("productid")]
    public Guid ProductId { get; set; }

    [JsonPropertyName("sellerid")]
    public Guid SellerId { get; set; }

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }

    [JsonPropertyName("reserved")]
    public int Reserved { get; set; }
}