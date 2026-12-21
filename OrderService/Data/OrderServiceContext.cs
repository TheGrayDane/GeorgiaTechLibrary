using Microsoft.EntityFrameworkCore;
using OrderService.Model;

namespace OrderService.Data;

public class OrderServiceContext : DbContext
{
    public OrderServiceContext(DbContextOptions<OrderServiceContext> options)
        : base(options)
    {
        
    }
    
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderLine> OrderLines { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Shipment> Shipments { get; set; }
    public DbSet<ShipmentProvicer> ShipmentProvicers { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Order>();
        builder.Entity<OrderLine>();
        builder.Entity<Customer>();
        builder.Entity<Shipment>();
    }
}