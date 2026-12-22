
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderService.Data;
using OrderService.Model;
using OrderService.Services;
using OrderService.Workers;

var builder = Host.CreateApplicationBuilder(args);

var foo = builder.Configuration.GetConnectionString("Orders")?? throw new InvalidOperationException(
    "Connection string 'Orders' is missing.");

builder.Services.AddDbContext<OrderServiceContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Orders"), 
        o => o .SetPostgresVersion(19, 0)));

builder.Services.AddScoped<OrderHandleService>();
builder.Services.AddHostedService<QueueWorker>();
await builder.Build().RunAsync();

