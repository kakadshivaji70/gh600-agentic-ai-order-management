using Microsoft.EntityFrameworkCore;
using OrderService.Application;

namespace OrderService.Infrastructure;

public sealed class ProductReferenceRepository(OrderDbContext dbContext) : IProductReferenceRepository
{
    public async Task<IReadOnlyCollection<Application.ProductReference>> FindAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken)
    {
        var products = await dbContext.ProductReferences
            .AsNoTracking()
            .Where(reference => reference.IsActive && productIds.Contains(reference.Id))
            .ToListAsync(cancellationToken);

        return products
            .Select(product => new Application.ProductReference(product.Id, product.UnitPrice, product.CurrencyCode))
            .ToArray();
    }
}
