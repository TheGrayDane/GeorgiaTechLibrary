using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrderService.Model;

[Table("customer")]
public class Customer
{
    [Key] [Column("customer_id")][DefaultValue("uuidv7()")]  public Guid CustomerId { get; set; }
    [Column("user_id")] public Guid UserId { get; set; } //their global id
    [Column("name")] [MaxLength(100)] public string Name { get; set; }
    [Column("address")] [MaxLength(100)] public string Address { get; set; }
    [Column("postal_code")] [MaxLength(10)] public string Postalcode { get; set; }
    [Column("city")] [MaxLength(50)] public string City { get; set; }
    [Column("email")] [MaxLength(100)] public string Email { get; set; }
    [Column("phone")] [MaxLength(20)] public string Phone { get; set; }
}