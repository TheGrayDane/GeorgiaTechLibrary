
using OrderService.Model;

namespace OrderService.Model;

public class Order
{
    public string Orderid { get; set; }

    public int Status { get; set; }


    public int Orderlinecount { get; set; }


    public int Quantitytotal { get; set; }


    public int Reservedtotal { get; set; }


    public int Totalamount { get; set; }


    public int Totaldiscount { get; set; }


    public Customer Customer { get; set; }

   
    public Shipment Shipment { get; set; }

    public List<OrderLine> OrderLines { get; set; }
}