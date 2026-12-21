using System.Data.Entity;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using OrderService.Data;
using OrderService.DTO;
using RabbitMQ.Client;

namespace OrderService.Workers;

public class QueueWorker(ILogger<QueueWorker> log, IConfiguration config, IServiceScopeFactory scopeFactory) : BackgroundService
{
    private readonly ILogger<QueueWorker> _log;
    private readonly string _host = config["RabbitMQ:Host"];
    private readonly string _queue = config["RabbitMQ:ReceivingQueue"];
    private readonly string _userName = config["RabbitMQ:UserName"];
    private readonly string _password = config["RabbitMQ:PassWord"];
    private readonly int _maxConcurrent = config.GetValue("RabbitMQ:MaxConcurrent", 5);//get value from config, default 5
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private DbContext _dbContext;
    /// <summary>
    /// Runs the queue handler in a loop, cancel with ctrl + c
    /// </summary>
    /// <param name="stoppingToken"></param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Reads messages 
    /// </summary>
    /// <param name="ct"></param>
    private async Task ConsumeAsync(CancellationToken ct)
    {
        // We handle reconnects ourselves (see ExecuteAsync), so turn the client's off.
        var factory = new ConnectionFactory
        {
            HostName = _host,
            UserName = _userName,
            Password = _password,
            AutomaticRecoveryEnabled = false
        };

        await using var connection = await factory.CreateConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);

        
        await channel.QueueDeclareAsync(
            queue: _queue, 
            durable: true, 
            exclusive: false, 
            autoDelete: false,
            cancellationToken: ct,
            arguments: new Dictionary<string, object?> { { "x-queue-type", "quorum" }});

        var slots = new SemaphoreSlim(_maxConcurrent, _maxConcurrent); // free worker slots
        var channelLock = new SemaphoreSlim(1, 1); // channel calls one at a time
        var inFlight = 0;

        try
        {
            while (!ct.IsCancellationRequested)
            {
                // Only take a message from the queue when a slot is free
                await slots.WaitAsync(ct);

                BasicGetResult? msg;
                try
                {
                    await channelLock.WaitAsync(ct);
                    try
                    {
                        msg = await channel.BasicGetAsync(_queue, autoAck: false, ct);
                    }
                    finally
                    {
                        channelLock.Release();
                    }
                }
                catch
                {
                    slots.Release();
                    throw;
                }

                if (msg is null)
                {
                    slots.Release();
                    await Task.Delay(500, ct); // queue empty, check again shortly
                    continue;
                }

                _ = Task.Run(() => HandleAsync(msg, channel, channelLock, slots,
                    () => Interlocked.Increment(ref inFlight),
                    () => Interlocked.Decrement(ref inFlight)));
            }
        }
        finally
        {
            // Wait for in-flight messages to finish before closing the connection
            for (var i = 0; i < _maxConcurrent; i++)
                await slots.WaitAsync(CancellationToken.None);
        }
    }

    /// <summary>
    /// This is the messages handler
    /// </summary>
    /// <param name="msg"></param>
    /// <param name="channel"></param>
    /// <param name="channelLock"></param>
    /// <param name="slots"></param>
    /// <param name="enter"></param>
    /// <param name="leave"></param>
    private async Task HandleAsync(
        BasicGetResult msg,
        IChannel channel,
        SemaphoreSlim channelLock,
        SemaphoreSlim slots,
        Func<int> enter,
        Func<int> leave)
    {
        //creating one contxt for each run, prevent data leak
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderServiceContext>();
        
        var body = Encoding.UTF8.GetString(msg.Body.Span);
        try
        {
            // Here we handle the messages
            Console.WriteLine($"this was the message -> {body}");

            var order = JsonConvert.DeserializeObject<OrderDTO>(body);
            var worker = new OrderWorker(dbContext);
            switch (order.Envelope.Header.MessageType)
            {
                case "":
                    break;
            }
            await worker.HandleInCommingOrders(order);
            
            await AckAsync(channel, channelLock, msg.DeliveryTag, ack: true);
        }
        catch (Exception ex)
        {
            _log.LogError("[error] \"{Body}\": {Message}", body, ex.Message);
            try
            {
                await AckAsync(channel, channelLock, msg.DeliveryTag, ack: false);
            }
            catch
            {
                /* Something went wrong, RabbitMQ will requeue the message, we need to have logging here*/
            }
        }
        finally
        {
            leave();
            slots.Release(); // New message can be handled
        }
    }

    /// <summary>
    /// acknowledge a message if message has been handled 
    /// </summary>
    /// <param name="channel"></param>
    /// <param name="channelLock"></param>
    /// <param name="tag"></param>
    /// <param name="ack"></param>
    private static async Task AckAsync(IChannel channel, SemaphoreSlim channelLock, ulong tag, bool ack)
    {
        await channelLock.WaitAsync();
        try
        {
            if (ack)
                await channel.BasicAckAsync(tag, multiple: false);
            else
                await channel.BasicNackAsync(tag, multiple: false, requeue: false);
        }
        finally
        {
            channelLock.Release();
        }
    }
}