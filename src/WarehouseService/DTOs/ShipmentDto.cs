using System.Text.Json.Serialization;

namespace WarehouseService.DTOs;

public class ShipmentDto
{
    // Identifies the selected shipment provider.
    [JsonPropertyName("provider")]
    public Guid Provider { get; set; }

    [JsonPropertyName("providername")]
    public string ProviderName { get; set; } = string.Empty;

    // Keeps delivery information separate from customer information,
    // allowing orders to be shipped to a different recipient.
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;

    [JsonPropertyName("postalcode")]
    public string PostalCode { get; set; } = string.Empty;

    [JsonPropertyName("city")]
    public string City { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("phone")]
    public string Phone { get; set; } = string.Empty;
}