using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrderService.Model;

[Table("order_line")]
public class OrderLine
{
    [Key][Column("line_id")] public Guid LineId { get; set; }
    [Column("line_number")] public int Linenumber { get; set; }
    [Column("product_id")] public Guid Productid { get; set; }
    [Column("quantity")] public int Quantity { get; set; }
    [Column("reserved")] public int Reserved { get; set; }
    [Column("price")] public decimal Price { get; set; }
    [Column("discount")] public decimal Discount { get; set; }
}