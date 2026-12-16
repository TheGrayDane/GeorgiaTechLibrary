using System.Text.Json.Serialization;

namespace WarehouseService.DTOs;

public class CustomerDto
{
    // Preserves the customer identity across services.
    [JsonPropertyName("customerid")]
    public Guid CustomerId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;

    // Uses a string to preserve leading zeros
    // and support international postal codes.
    [JsonPropertyName("postalcode")]
    public string PostalCode { get; set; } = string.Empty;

    [JsonPropertyName("city")]
    public string City { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    // Uses a string to support international country codes
    // and different phone number formats.
    [JsonPropertyName("phone")]
    public string Phone { get; set; } = string.Empty;
}