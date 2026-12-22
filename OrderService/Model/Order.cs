using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using OrderService.Model;

namespace OrderService.Model;

[Table("order")]
public class Order
{
    [Key, Column("order_id")]  public Guid Orderid { get; set; }
    [Column("status")] public int Status { get; set; }
    [Column("order_line_count")] public int Orderlinecount { get; set; }
    [Column("quantity_total")] public int Quantitytotal { get; set; }
    [Column("reserved_total")] public int Reservedtotal { get; set; }
    [Column("total_amount")] public decimal Totalamount { get; set; }
    [Column("total_discount")] public decimal Totaldiscount { get; set; }
    [Column("customer")] public Customer Customer { get; set; }
    [Column("shipment")] public Shipment Shipment { get; set; }
    [Column("orderlines")] public List<OrderLine> OrderLines { get; set; }
}