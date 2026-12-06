using Newtonsoft.Json;

namespace GeorgiaTechLibrary.Models;

public class ShoppingCart
{
    [JsonProperty("orderid")]
    public string OrderId {get; set;} = string.Empty;

    [JsonProperty("status")]
    public int Status {get; set;} = 1;
    
    [JsonProperty("orderlinecount")]
    public int OrderLineCount {get; set;}
    
    [JsonProperty("quantitytotal")]
    public int QuantityTotal {get; set;}
    
    [JsonProperty("reservedtotal")]
    public int ReservedTotal {get; set;}
    
    [JsonProperty("totalamount")]
    public decimal TotalAmount {get; set;}
    
    [JsonProperty("totaldiscount")]
    public decimal TotalDiscount {get; set;}
    
    [JsonProperty("customer")]
    public CustomerAddress Customer {get; set;} = new CustomerAddress();
    
    [JsonProperty("shipment")]
    public ShipmentAddress Shipment {get; set;} = new ShipmentAddress();

    [JsonProperty("orderlines")] 
    public List<OrderLine> OrderLines { get; set; } = new List<OrderLine>();
}

public class OrderLine
{
    [JsonProperty("linenumber")]
    public int LineNumber {get; set;}

    [JsonProperty("productid")]
    public string ProductId {get; set;}

    [JsonProperty("quantity")]
    public int Quantity {get; set;}

    [JsonProperty("reserved")]
    public int Reserved {get; set;}

    [JsonProperty("price")]
    public decimal Price {get; set;}

    [JsonProperty("discount")]
    public decimal Discount {get; set;}
}

public class CustomerAddress : AddressModel
{
    [JsonProperty("customerid")]
    public string CustomerId {get; set;}

}


public class ShipmentAddress : AddressModel
{
    [JsonProperty("provider")]
    public string Provider {get; set;}

    [JsonProperty("providername")]
    public string ProviderName {get; set;}
}

public class AddressModel
{
    [JsonProperty("name")]
    public string Name {get; set;}

    [JsonProperty("address")]
    public string Address {get; set;}

    [JsonProperty("postalcode")]
    public string Postalcode {get; set;}

    [JsonProperty("city")]
    public string City {get; set;}

    [JsonProperty("email")]
    public string Email {get; set;}

    [JsonProperty("phone")]
    public string Phone {get; set;}
}