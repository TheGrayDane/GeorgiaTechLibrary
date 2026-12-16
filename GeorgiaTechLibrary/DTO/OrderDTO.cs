using Newtonsoft.Json;

namespace GeorgiaTechLibrary.DTO;

public class OrderDTO
{
    [JsonProperty("messageId")]
    public Guid MessageId { get; set; }

    [JsonProperty("envelope")]
    public Envelope Envelope { get; set; }
    
}


public class Envelope
{
    [JsonProperty("header")]
    public Header Header { get; set; }

    [JsonProperty("body")]
    public Body Body { get; set; }
}


public class Header
{
    [JsonProperty("timestamp")]
    public DateTime Timestamp { get; set; }

    [JsonProperty("senderId")]
    public string SenderId { get; set; }

    [JsonProperty("senderType")]
    public string SenderType { get; set; }

    [JsonProperty("messageType")]
    public string MessageType { get; set; }

    [JsonProperty("version")]
    public string Version { get; set; }
}

public class Body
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
    public int ReservedTotal {get; set;} = 0;
    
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
    public int Reserved {get; set;} = 0;

    [JsonProperty("price")]
    public decimal Price {get; set;}

    [JsonProperty("discount")]
    public decimal Discount {get; set;}
}

public class CustomerAddress : Models.AddressModel
{
    [JsonProperty("customerid")]
    public string CustomerId {get; set;}

}


public class ShipmentAddress : Models.AddressModel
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