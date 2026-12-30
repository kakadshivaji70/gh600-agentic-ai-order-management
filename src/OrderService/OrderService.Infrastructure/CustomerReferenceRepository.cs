using Microsoft.EntityFrameworkCore;
using OrderService.Application;

namespace OrderService.Infrastructure;

public sealed class CustomerReferenceRepository(OrderDbContext dbContext) : ICustomerReferenceRepository
{
    public async Task<Application.CustomerReference?> FindAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var customer = await dbContext.CustomerReferences
            .AsNoTracking()
            .SingleOrDefaultAsync(reference => reference.Id == customerId && reference.IsActive, cancellationToken);

        return customer is null ? null : new Application.CustomerReference(customer.Id);
    }
}
