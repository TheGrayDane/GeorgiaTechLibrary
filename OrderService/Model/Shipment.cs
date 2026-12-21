using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrderService.Model;

[Table("shipment")]
public class Shipment
{
    [Key] [Column("shipment_id")] [DefaultValue("uuidv7()")] public Guid ShipmentId { get; set; }
    [Column("provider_name")] [MaxLength(100)] public string ProviderName { get; set; }
    [Column("provider_id")] [MaxLength(100)] public Guid ProviderId { get; set; }
    [Column("name")] [MaxLength(100)] public string Name { get; set; }
    [Column("address")] [MaxLength(100)] public string Address { get; set; }
    [Column("postal_code")] [MaxLength(10)] public string Postalcode { get; set; }
    [Column("city")] [MaxLength(50)] public string City { get; set; }
    [Column("email")] [MaxLength(50)] public string Email { get; set; }
    [Column("phone")] [MaxLength(20)] public string Phone { get; set; }
}

[Table("shipment_provider")]
public class ShipmentProvicer
{
    [Key]
    [Column("provider_id")]
    [MaxLength(100)]
    public Guid ProviderId { get; set; }

    [Column("provider_name")]
    [MaxLength(100), Required]
    public required string ProviderName { get; set; }
}