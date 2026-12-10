using System.ComponentModel.DataAnnotations;

namespace OrderServicd.Model;

public class OrderLine
{
    [Key]
    public Guid LineId { get; set; }
    
    public int Linenumber { get; set; }
   
    public string Productid { get; set; }

    public int Quantity { get; set; }

    public int Reserved { get; set; }

    public int Price { get; set; }

    public int Discount { get; set; }
}