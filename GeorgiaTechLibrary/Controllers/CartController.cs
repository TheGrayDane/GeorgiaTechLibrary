using GeorgiaTechLibrary.DTO;
using GeorgiaTechLibrary.Models;
using GeorgiaTechLibrary.Workers;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using CustomerAddress = GeorgiaTechLibrary.DTO.CustomerAddress;
using OrderLine = GeorgiaTechLibrary.DTO.OrderLine;
using ShipmentAddress = GeorgiaTechLibrary.DTO.ShipmentAddress;

namespace GeorgiaTechLibrary.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CartController : ControllerBase
{
    [HttpPost]
    public IActionResult Post([FromBody] ShoppingCart cart)
    {
        if (cart == null)
            return BadRequest("An error occured, please contact support");

        var worker = new OrderWorker();

        worker.HandleShoppingCart(CreateOrderDTO(cart));

        return Ok(new
        {
            received = true
        });
    }


    private OrderDTO CreateOrderDTO(ShoppingCart cart)
    {
        var result = new OrderDTO();
        result.MessageId = Guid.NewGuid();

        var env = new Envelope();
        var head = new Header();
        var body = new Body();
        head.MessageType = "NewOrder";
        head.SenderId = "System";
        head.SenderType = "CreateOrder";
        head.Timestamp = DateTime.UtcNow;
        head.Version = "1.0";

        body.OrderId = cart.OrderId;
        body.OrderLineCount = cart.OrderLineCount;
        body.QuantityTotal = cart.QuantityTotal;
        body.TotalAmount = cart.TotalAmount;
        body.TotalDiscount = cart.TotalDiscount;
        var adr = cart.Customer;
        var ship = cart.Shipment;
        body.Customer = new CustomerAddress
        {
            CustomerId = adr.CustomerId, 
            Name =  adr.Name,
            Address = adr.Address,
            Postalcode =  adr.Postalcode,
            City = adr.City,
            Email = adr.Email,
            Phone = adr.Phone
        };
        body.Shipment = new ShipmentAddress
        {
            Provider = ship.Provider,
            ProviderName = ship.ProviderName,
            Name = ship.Name,
            Address = ship.Address,
            Postalcode = ship.Postalcode,
            City = ship.City,
            Email = ship.Email,
            Phone = ship.Phone
        };
        foreach (var line in cart.OrderLines)
        {
            body.OrderLines.Add(new OrderLine
            {
                LineNumber = line.LineNumber, 
                ProductId = line.ProductId,
                Quantity = line.Quantity, 
                Discount = line.Discount, 
                Price = line.Price
            });
        }

        env.Header = head;
        env.Body = body;
        result.Envelope = env; 

        return result;
    }
}