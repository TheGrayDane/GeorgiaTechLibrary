using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderServicd.Workers;

// var host = Host.CreateDefaultBuilder(args)
//     .ConfigureServices(services => { services.AddTransient<QueueWorker>(); }).Build();
//
// host.Services.GetRequiredService<QueueWorker>();
//

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<QueueWorker>();

await builder.Build().RunAsync();