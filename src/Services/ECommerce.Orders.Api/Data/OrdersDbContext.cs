using ECommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Orders.Api.Data;

public class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<OrderStatusEvent> OrderStatusEvents => Set<OrderStatusEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(e =>
        {
            e.ToTable("Orders");
            e.HasKey(x => x.Id);
            e.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            e.Property(x => x.IdempotencyKey).HasMaxLength(128);
            e.HasIndex(x => x.IdempotencyKey).IsUnique();
            e.HasMany(x => x.Lines).WithOne(x => x.Order).HasForeignKey(x => x.OrderId);
            e.HasMany(x => x.Payments).WithOne(x => x.Order).HasForeignKey(x => x.OrderId);
            e.HasMany(x => x.Shipments).WithOne(x => x.Order).HasForeignKey(x => x.OrderId);
            e.HasMany(x => x.StatusEvents).WithOne(x => x.Order).HasForeignKey(x => x.OrderId);
        });

        modelBuilder.Entity<OrderLine>(e =>
        {
            e.ToTable("OrderLines");
            e.HasKey(x => x.Id);
            e.Property(x => x.ProductSku).HasMaxLength(64).IsRequired();
            e.Property(x => x.ProductTitle).HasMaxLength(512).IsRequired();
            e.HasOne(x => x.Order).WithMany(o => o.Lines).HasForeignKey(x => x.OrderId);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.ToTable("Payments");
            e.HasKey(x => x.Id);
            e.Property(x => x.ProviderRef).HasMaxLength(255).IsRequired();
            e.Property(x => x.IdempotencyKey).HasMaxLength(128);
            e.HasIndex(x => x.IdempotencyKey).IsUnique();
            e.HasOne(x => x.Order).WithMany(o => o.Payments).HasForeignKey(x => x.OrderId);
        });

        modelBuilder.Entity<Shipment>(e =>
        {
            e.ToTable("Shipments");
            e.HasKey(x => x.Id);
            e.Property(x => x.TrackingNumber).HasMaxLength(128);
            e.Property(x => x.LabelUrl).HasMaxLength(2048);
            e.HasOne(x => x.Order).WithMany(o => o.Shipments).HasForeignKey(x => x.OrderId);
        });

        modelBuilder.Entity<OrderStatusEvent>(e =>
        {
            e.ToTable("OrderStatusEvents");
            e.HasKey(x => x.Id);
            e.Property(x => x.Source).HasMaxLength(64).IsRequired();
            e.HasOne(x => x.Order).WithMany(o => o.StatusEvents).HasForeignKey(x => x.OrderId);
        });
    }
}
