using OrderService.Domain;

namespace OrderService.Application;

public interface ICustomerReferenceRepository
{
    Task<CustomerReference?> FindAsync(Guid customerId, CancellationToken cancellationToken);
}

public interface IProductReferenceRepository
{
    Task<IReadOnlyCollection<ProductReference>> FindAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken);
}

public interface IOrderRepository
{
    Task CreateAsync(Order order, CancellationToken cancellationToken);
}
