using Microsoft.EntityFrameworkCore;
using NotificationService.Models;

namespace NotificationService.Data;

public class NotificationDbContext : DbContext
{
    public NotificationDbContext(
        DbContextOptions<NotificationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Notification> Notifications
        => Set<Notification>();

    public DbSet<ProcessedMessage> ProcessedMessages
        => Set<ProcessedMessage>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(n => n.Id);

            entity.HasIndex(n => new
            {
                n.OrderId,
                n.SellerId
            }).IsUnique();

            entity.Property(n => n.Message)
                .IsRequired();

            entity.Property(n => n.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();
        });

        modelBuilder.Entity<ProcessedMessage>(entity =>
        {
            entity.HasKey(m => m.MessageId);

            entity.Property(m => m.MessageId)
                .HasMaxLength(255)
                .IsRequired();
        });
    }
}