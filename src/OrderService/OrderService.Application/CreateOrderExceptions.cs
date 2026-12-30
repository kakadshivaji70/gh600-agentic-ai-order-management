namespace OrderService.Application;

public sealed class CreateOrderValidationException(string message) : Exception(message);

public sealed class CustomerNotFoundException(Guid customerId) : Exception($"Customer '{customerId}' was not found.")
{
    public Guid CustomerId { get; } = customerId;
}

public sealed class ProductNotFoundException(Guid productId) : Exception($"Product '{productId}' was not found.")
{
    public Guid ProductId { get; } = productId;
}
