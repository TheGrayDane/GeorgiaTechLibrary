using System.ComponentModel.DataAnnotations;

namespace OrderService.Model;

public class Customer
{
    [Key]
    public Guid CId { get; set; }
    
    public Guid CustomerId { get; set; } //their global id
    
    public string Name { get; set; }

    public string Address { get; set; }

    public string Postalcode { get; set; }

    public string City { get; set; }

    public string Email { get; set; }

    public string Phone { get; set; }
}