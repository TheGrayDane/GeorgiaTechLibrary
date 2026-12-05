using Newtonsoft.Json;

namespace OrderServicd.Models;

public class OrderMessage
{
    [JsonProperty("messageId")]
    public string MessageId;

    [JsonProperty("envelope")]
    public Envelope Envelope;
}


public class Envelope
{
    [JsonProperty("header")]
    public Header Header;

    [JsonProperty("body")]
    public Body Body;
}


public class Header
{
    [JsonProperty("timestamp")]
    public DateTime Timestamp;

    [JsonProperty("senderId")]
    public string SenderId;

    [JsonProperty("senderType")]
    public string SenderType;

    [JsonProperty("messageType")]
    public string MessageType;

    [JsonProperty("version")]
    public string Version;
}

public class Body
{
    [JsonProperty("ordreid")]
    public string Ordreid;

    [JsonProperty("status")]
    public int Status;

    [JsonProperty("orderlinecount")]
    public int Orderlinecount;

    [JsonProperty("quantitytotal")]
    public int Quantitytotal;

    [JsonProperty("reservedtotal")]
    public int Reservedtotal;

    [JsonProperty("totalamount")]
    public int Totalamount;

    [JsonProperty("totaldiscount")]
    public int Totaldiscount;

    [JsonProperty("customer")]
    public Customer Customer;

    [JsonProperty("shipment")]
    public Shipment Shipment;

    [JsonProperty("ordrelines")]
    public List<Ordreline> Ordrelines;
}

public class Customer : AddressModel
{
    [JsonProperty("customerid")]
    public string Customerid;

}


public class Ordreline
{
    [JsonProperty("linenumber")]
    public int Linenumber;

    [JsonProperty("productid")]
    public string Productid;

    [JsonProperty("quantity")]
    public int Quantity;

    [JsonProperty("reserved")]
    public int Reserved;

    [JsonProperty("price")]
    public int Price;

    [JsonProperty("discount")]
    public int Discount;
}

public class Shipment : AddressModel
{
    [JsonProperty("provider")]
    public string Provider;

    [JsonProperty("providername")]
    public string Providername;
}

public class AddressModel
{
    [JsonProperty("name")]
    public string Name;

    [JsonProperty("address")]
    public string Address;

    [JsonProperty("postalcode")]
    public string Postalcode;

    [JsonProperty("city")]
    public string City;

    [JsonProperty("email")]
    public string Email;

    [JsonProperty("phone")]
    public string Phone;
}