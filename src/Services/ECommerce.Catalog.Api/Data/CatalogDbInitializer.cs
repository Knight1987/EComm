using ECommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ECommerce.Catalog.Api.Data;

public static class CatalogDbInitializer
{
    public static readonly Guid DefaultWarehouseId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("CatalogSeed");

        await db.Database.MigrateAsync(ct);

        if (await db.Warehouses.AnyAsync(ct))
            return;

        logger.LogInformation("Seeding catalog database.");

        var wh = new Warehouse
        {
            Id = DefaultWarehouseId,
            Code = "DEFAULT",
            Name = "Default DC"
        };
        db.Warehouses.Add(wh);

        var products = new[]
        {
            new Product
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                Sku = "SKU-1001",
                Title = "Wireless Headphones",
                Description = "Noise cancelling, 30h battery.",
                BasePriceCents = 19999,
                Currency = "USD",
                IsActive = true,
                UpdatedAt = DateTimeOffset.UtcNow
            },
            new Product
            {
                Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                Sku = "SKU-1002",
                Title = "USB-C Dock",
                Description = "Dual display, 85W pass-through.",
                BasePriceCents = 12950,
                Currency = "USD",
                IsActive = true,
                UpdatedAt = DateTimeOffset.UtcNow
            },
            new Product
            {
                Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
                Sku = "SKU-1003",
                Title = "Mechanical Keyboard",
                Description = "Hot-swap, tactile switches.",
                BasePriceCents = 15900,
                Currency = "USD",
                IsActive = true,
                UpdatedAt = DateTimeOffset.UtcNow
            }
        };
        db.Products.AddRange(products);

        foreach (var p in products)
        {
            db.InventoryStocks.Add(new InventoryStock
            {
                ProductId = p.Id,
                WarehouseId = wh.Id,
                Quantity = 5000,
                Reserved = 0
            });
        }

        await db.SaveChangesAsync(ct);
    }
}
