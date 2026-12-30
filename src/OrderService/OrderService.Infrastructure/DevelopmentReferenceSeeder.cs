using Microsoft.EntityFrameworkCore;

namespace OrderService.Infrastructure;

public static class DevelopmentReferenceSeeder
{
    public static async Task SeedAsync(OrderDbContext dbContext, CancellationToken cancellationToken)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);

        if (!await dbContext.CustomerReferences.AnyAsync(cancellationToken))
        {
            dbContext.CustomerReferences.AddRange(
                new CustomerReference(Guid.Parse("00000000-0000-0000-0000-000000000001")),
                new CustomerReference(Guid.Parse("00000000-0000-0000-0000-000000000002")));
        }

        if (!await dbContext.ProductReferences.AnyAsync(cancellationToken))
        {
            dbContext.ProductReferences.AddRange(
                new ProductReference(Guid.Parse("00000000-0000-0000-0000-000000000101"), 149.50m),
                new ProductReference(Guid.Parse("00000000-0000-0000-0000-000000000102"), 299.00m),
                new ProductReference(Guid.Parse("00000000-0000-0000-0000-000000000103"), 49.25m));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
