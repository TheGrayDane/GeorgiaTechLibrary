using System.ComponentModel.DataAnnotations;

namespace OrderService.Model;

public class Shipment
{
    [Key]
    public Guid ShipmentId { get; set; }
    
    public string Name { get; set; }

    public string Address { get; set; }

    public string Postalcode { get; set; }

    public string City { get; set; }

    public string Email { get; set; }

    public string Phone { get; set; }
}