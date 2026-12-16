using System.Data.Entity;
using OrderService.Data;
using OrderService.DTO;
using OrderService.Model;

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
        var result = new Order();



        return result;
    }
}