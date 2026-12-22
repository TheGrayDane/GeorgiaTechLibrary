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
        base.OnModelCreating(builder);
        
        builder.Entity<Order>()
            .Property(e => e.Orderid)
            .HasDefaultValueSql("uuidv7()");
        builder.Entity<OrderLine>()
            .Property(e => e.LineId)
            .HasDefaultValueSql("uuidv7()");
        builder.Entity<Customer>()
            .Property(e => e.CustomerId)
            .HasDefaultValueSql("uuidv7()");
        builder.Entity<Shipment>()
            .Property(e => e.ShipmentId)
            .HasDefaultValueSql("uuidv7()");
        builder.Entity<ShipmentProvicer>()
            .Property(e => e.ProviderId)
            .HasDefaultValueSql("uuidv7()");
    }
}