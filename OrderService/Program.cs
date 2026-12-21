
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderService.Data;
using OrderService.Model;
using OrderService.Workers;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddDbContext<OrderServiceContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Orders"), 
        o => o .SetPostgresVersion(19, 0)));


builder.Services.AddHostedService<QueueWorker>();
await builder.Build().RunAsync();

