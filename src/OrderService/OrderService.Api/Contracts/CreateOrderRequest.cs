namespace OrderService.Api.Contracts;

public sealed record CreateOrderItemRequest(Guid ProductId, int Quantity);

public sealed record CreateOrderRequest(Guid CustomerId, IReadOnlyCollection<CreateOrderItemRequest> Items);

public sealed record CreateOrderResponse(Guid OrderId, string OrderStatus, decimal TotalAmount);
