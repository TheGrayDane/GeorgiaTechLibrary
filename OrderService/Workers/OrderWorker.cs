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
    private List<ShipmentProvicer> _shipmentProvicers;
    public OrderWorker(OrderServiceContext context)
    {
        _dbContext = context;
        _shipmentProvicers = _dbContext.ShipmentProvicers.ToList();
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
        var sipmentProvider = _shipmentProvicers.FirstOrDefault(x => x.ProviderId == s.Provider);
        result.Shipment = new Shipment
        {
            ShipmentProvicer = sipmentProvider,
            Name =  s.Name,
            Address = s.Address,
            City = s.City,
            Postalcode = s.Postalcode,
            Phone = s.Phone,
            Email =  s.Email
        };
        result.OrderLines = new List<OrderLine>();
        foreach (var line in o.Ordrelines)
        {
            result.OrderLines.Add(new OrderLine
            {
                Linenumber = line.Linenumber,
                Productid = line.Productid,
                Quantity = line.Quantity,
                Reserved = line.Reserved,
                Price =  line.Price,
                Discount =  line.Discount
            });
        }
        return result;
    }
}