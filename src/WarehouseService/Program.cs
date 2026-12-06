using Microsoft.EntityFrameworkCore;
using WarehouseService.Data;
using WarehouseService.Services;
using WarehouseService.Validation;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Register the Warehouse database context in the dependency
// injection container and configure PostgreSQL as the provider.
builder.Services.AddDbContext<WarehouseDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("WarehouseDb")));

var app = builder.Build();

// Register the reservation service with a scoped lifetime
// to isolate database operations between processing scopes.
builder.Services.AddScoped<StockReservationService>();

// Register the stateless validator for reuse across the application.
builder.Services.AddSingleton<OrderMessageValidator>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
