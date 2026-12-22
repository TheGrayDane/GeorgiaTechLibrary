using Newtonsoft.Json;

namespace OrderService.DTO;

public class OrderDTO
{
    [JsonProperty("messageId")]
    public string MessageId { get; set; }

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
    public string Orderid { get; set; }

    [JsonProperty("status")]
    public int Status { get; set; }

    [JsonProperty("orderlinecount")]
    public int Orderlinecount { get; set; }

    [JsonProperty("quantitytotal")]
    public int Quantitytotal { get; set; }

    [JsonProperty("reservedtotal")]
    public int Reservedtotal { get; set; }

    [JsonProperty("totalamount")]
    public decimal Totalamount { get; set; }

    [JsonProperty("totaldiscount")]
    public decimal Totaldiscount { get; set; }

    [JsonProperty("customer")]
    public Customer Customer { get; set; }

    [JsonProperty("shipment")]
    public Shipment Shipment { get; set; }

    [JsonProperty("orderlines")]
    public List<Orderline> Ordrelines { get; set; }
}

public class Customer : AddressModel
{
    [JsonProperty("customerid")]
    public Guid UserId { get; set; }

}


public class Orderline
{
    [JsonProperty("linenumber")]
    public int Linenumber { get; set; }

    [JsonProperty("productid")]
    public Guid Productid { get; set; }

    [JsonProperty("quantity")]
    public int Quantity { get; set; }

    [JsonProperty("reserved")]
    public int Reserved { get; set; }

    [JsonProperty("price")]
    public decimal Price { get; set; }

    [JsonProperty("discount")]
    public decimal Discount { get; set; }
}

public class Shipment : AddressModel
{
    [JsonProperty("provider")]
    public Guid Provider { get; set; }

    [JsonProperty("providername")]
    public string Providername { get; set; }
}

public class AddressModel
{
    [JsonProperty("name")]
    public string Name { get; set; }

    [JsonProperty("address")]
    public string Address { get; set; }

    [JsonProperty("postalcode")]
    public string Postalcode { get; set; }

    [JsonProperty("city")]
    public string City { get; set; }

    [JsonProperty("email")]
    public string Email { get; set; }

    [JsonProperty("phone")]
    public string Phone { get; set; }
}