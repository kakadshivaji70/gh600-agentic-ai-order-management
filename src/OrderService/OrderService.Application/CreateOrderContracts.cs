namespace OrderService.Application;

public sealed record CreateOrderItemCommand(Guid ProductId, int Quantity);

public sealed record CreateOrderCommand(Guid CustomerId, IReadOnlyCollection<CreateOrderItemCommand> Items);

public sealed record CreateOrderResult(Guid OrderId, OrderService.Domain.OrderStatus OrderStatus, decimal TotalAmount);

public sealed record CustomerReference(Guid Id);

public sealed record ProductReference(Guid Id, decimal UnitPrice, string CurrencyCode);
