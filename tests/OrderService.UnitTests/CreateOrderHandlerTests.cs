using OrderService.Application;
using OrderService.Domain;

namespace OrderService.UnitTests;

public sealed class CreateOrderHandlerTests
{
    [Fact]
    public async Task CreatesOrderWithServerSidePriceAndInrTotal()
    {
        var customerReferences = new CustomerReferenceRepositoryFake(
            new CustomerReference(Guid.Parse("00000000-0000-0000-0000-000000000001")));
        var productReferences = new ProductReferenceRepositoryFake(
            new ProductReference(Guid.Parse("00000000-0000-0000-0000-000000000101"), 149.50m, "INR"));
        var orders = new OrderRepositoryFake();
        var handler = new CreateOrderHandler(
            customerReferences,
            productReferences,
            orders,
            new CreateOrderOptions());

        var result = await handler.HandleAsync(
            new CreateOrderCommand(
                Guid.Parse("00000000-0000-0000-0000-000000000001"),
                [new CreateOrderItemCommand(Guid.Parse("00000000-0000-0000-0000-000000000101"), 2)]),
            CancellationToken.None);

        Assert.Equal(299.00m, result.TotalAmount);
        Assert.Single(orders.Created);
        Assert.Equal(149.50m, orders.Created.Single().Items.Single().UnitPrice);
    }

    [Fact]
    public async Task RejectsDuplicateProductIds()
    {
        var productId = Guid.Parse("00000000-0000-0000-0000-000000000101");
        var handler = CreateHandler(
            [new ProductReference(productId, 149.50m, "INR")],
            out var orders);

        await Assert.ThrowsAsync<CreateOrderValidationException>(() =>
            handler.HandleAsync(
                new CreateOrderCommand(
                    Guid.Parse("00000000-0000-0000-0000-000000000001"),
                    [
                        new CreateOrderItemCommand(productId, 1),
                        new CreateOrderItemCommand(productId, 2)
                    ]),
                CancellationToken.None));

        Assert.Empty(orders.Created);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task RejectsInvalidQuantity(int quantity)
    {
        var productId = Guid.Parse("00000000-0000-0000-0000-000000000101");
        var handler = CreateHandler(
            [new ProductReference(productId, 149.50m, "INR")],
            out var orders);

        await Assert.ThrowsAsync<CreateOrderValidationException>(() =>
            handler.HandleAsync(
                new CreateOrderCommand(
                    Guid.Parse("00000000-0000-0000-0000-000000000001"),
                    [new CreateOrderItemCommand(productId, quantity)]),
                CancellationToken.None));

        Assert.Empty(orders.Created);
    }

    [Fact]
    public async Task RejectsZeroOrNegativePrice()
    {
        var productId = Guid.Parse("00000000-0000-0000-0000-000000000101");
        var handler = CreateHandler(
            [new ProductReference(productId, 0m, "INR")],
            out var orders);

        await Assert.ThrowsAsync<CreateOrderValidationException>(() =>
            handler.HandleAsync(
                new CreateOrderCommand(
                    Guid.Parse("00000000-0000-0000-0000-000000000001"),
                    [new CreateOrderItemCommand(productId, 1)]),
                CancellationToken.None));

        Assert.Empty(orders.Created);
    }

    [Fact]
    public async Task RejectsUnknownCustomer()
    {
        var handler = new CreateOrderHandler(
            new CustomerReferenceRepositoryFake(),
            new ProductReferenceRepositoryFake(),
            new OrderRepositoryFake(),
            new CreateOrderOptions());

        await Assert.ThrowsAsync<CustomerNotFoundException>(() =>
            handler.HandleAsync(
                new CreateOrderCommand(
                    Guid.Parse("00000000-0000-0000-0000-000000000001"),
                    [new CreateOrderItemCommand(Guid.Parse("00000000-0000-0000-0000-000000000101"), 1)]),
                CancellationToken.None));
    }

    [Fact]
    public async Task RejectsMoreThanMaximumItems()
    {
        var items = Enumerable.Range(1, 101)
            .Select(index => new CreateOrderItemCommand(
                Guid.Parse($"00000000-0000-0000-0000-{index:D12}"),
                1))
            .ToArray();

        var handler = new CreateOrderHandler(
            new CustomerReferenceRepositoryFake(
                new CustomerReference(Guid.Parse("00000000-0000-0000-0000-000000000001"))),
            new ProductReferenceRepositoryFake(),
            new OrderRepositoryFake(),
            new CreateOrderOptions());

        await Assert.ThrowsAsync<CreateOrderValidationException>(() =>
            handler.HandleAsync(
                new CreateOrderCommand(
                    Guid.Parse("00000000-0000-0000-0000-000000000001"),
                    items),
                CancellationToken.None));
    }

    private static CreateOrderHandler CreateHandler(
        IReadOnlyCollection<ProductReference> products,
        out OrderRepositoryFake orders)
    {
        orders = new OrderRepositoryFake();
        return new CreateOrderHandler(
            new CustomerReferenceRepositoryFake(
                new CustomerReference(Guid.Parse("00000000-0000-0000-0000-000000000001"))),
            new ProductReferenceRepositoryFake(products),
            orders,
            new CreateOrderOptions());
    }

    private sealed class CustomerReferenceRepositoryFake(params CustomerReference[] customers)
        : ICustomerReferenceRepository
    {
        private readonly IReadOnlyCollection<CustomerReference> _customers = customers;

        public Task<CustomerReference?> FindAsync(Guid customerId, CancellationToken cancellationToken)
        {
            return Task.FromResult(_customers.SingleOrDefault(customer => customer.Id == customerId));
        }
    }

    private sealed class ProductReferenceRepositoryFake : IProductReferenceRepository
    {
        private readonly IReadOnlyCollection<ProductReference> _products;

        public ProductReferenceRepositoryFake(params ProductReference[] products)
            : this((IReadOnlyCollection<ProductReference>)products)
        {
        }

        public ProductReferenceRepositoryFake(IReadOnlyCollection<ProductReference> products)
        {
            _products = products;
        }

        public Task<IReadOnlyCollection<ProductReference>> FindAsync(
            IReadOnlyCollection<Guid> productIds,
            CancellationToken cancellationToken)
        {
            IReadOnlyCollection<ProductReference> matches =
                _products.Where(product => productIds.Contains(product.Id)).ToArray();
            return Task.FromResult(matches);
        }
    }

    private sealed class OrderRepositoryFake : IOrderRepository
    {
        public List<Order> Created { get; } = [];

        public Task CreateAsync(Order order, CancellationToken cancellationToken)
        {
            Created.Add(order);
            return Task.CompletedTask;
        }
    }
}
