using ECommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ECommerce.Identity.Api.Data;

public static class IdentityDbInitializer
{
    public static readonly Guid DemoUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid AdminUserId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentityDbInitializer");

        await db.Database.MigrateAsync(cancellationToken);

        if (await db.Users.AnyAsync(cancellationToken))
            return;

        logger.LogInformation("Seeding demo identity users.");

        db.Users.Add(new UserAccount
        {
            Id = DemoUserId,
            ExternalSub = "demo|seed-user",
            Email = "demo@example.com",
            PasswordHash = null,
            CountryCode = "US",
            CreatedAt = DateTimeOffset.UtcNow
        });

        db.Users.Add(new UserAccount
        {
            Id = AdminUserId,
            ExternalSub = "demo|admin-user",
            Email = "admin@example.com",
            PasswordHash = null,
            CountryCode = "US",
            CreatedAt = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
