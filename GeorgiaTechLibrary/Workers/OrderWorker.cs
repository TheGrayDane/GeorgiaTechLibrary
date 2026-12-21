using System.Text;
using GeorgiaTechLibrary.DTO;
using GeorgiaTechLibrary.Models;
using Newtonsoft.Json;
using RabbitMQ.Client;

namespace GeorgiaTechLibrary.Workers;

public class OrderWorker
{
    private readonly string _queueName = "OrderQueue";
    public async Task<string> HandleShoppingCart(OrderDTO order)
    {
        var message = JsonConvert.SerializeObject(order);
        
        
        var factory = new ConnectionFactory
            { HostName = "localhost", Port = 5672, UserName = "AdminGeorgia", Password = "SolenSkinner" };
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: _queueName, 
            durable: true, 
            exclusive: false, 
            autoDelete: false,
            arguments: new Dictionary<string, object?> { { "x-queue-type", "quorum" } });
        
        var body = Encoding.UTF8.GetBytes(message);

        await channel.BasicPublishAsync(exchange: string.Empty, routingKey: _queueName, body: body);

        return "Order completed";
    }
}