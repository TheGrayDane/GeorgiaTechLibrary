using System.Data.Entity;
using OrderService.Data;
using OrderService.DTO;
using OrderService.Model;
using Customer = OrderService.Model.Customer;
using Shipment = OrderService.Model.Shipment;

namespace OrderService.Workers;

public class OrderWorker
{

    private OrderServiceContext _dbContext;
    public OrderWorker(OrderServiceContext context)
    {
        _dbContext = context;
    }
    
    public async Task HandleInCommingOrders(OrderDTO orderDto)
    {
        //convert to order
        var order = ConvertOrderDtoToOrder(orderDto);
        await _dbContext.Orders.AddAsync(order);
        await _dbContext.SaveChangesAsync();
    }


    private Order ConvertOrderDtoToOrder(OrderDTO order)
    {
        var o = order.Envelope.Body;
        var result = new Order();
        result.Orderlinecount = o.Orderlinecount;
        result.Orderlinecount = o.Orderlinecount;
        result.Quantitytotal = o.Quantitytotal;
        result.Reservedtotal = o.Reservedtotal;
        result.Status = o.Status;
        var c = o.Customer;
        result.Customer = new Customer
        {
            UserId = c.UserId,
            Name = c.Name,
            Email = c.Email,
            Address = c.Address,
            City = c.City,
            Postalcode = c.Postalcode,
            Phone = c.Phone
        };
        var s = o.Shipment;
        result.Shipment = new Shipment
        {
            Name = s.Providername
        };
        return result;
    }
}