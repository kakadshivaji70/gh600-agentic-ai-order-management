using OrderService.Domain;

namespace OrderService.Application;

public sealed class CreateOrderHandler
{
    private readonly ICustomerReferenceRepository _customerReferences;
    private readonly IProductReferenceRepository _productReferences;
    private readonly IOrderRepository _orders;
    private readonly CreateOrderOptions _options;

    public CreateOrderHandler(
        ICustomerReferenceRepository customerReferences,
        IProductReferenceRepository productReferences,
        IOrderRepository orders,
        CreateOrderOptions options)
    {
        _customerReferences = customerReferences;
        _productReferences = productReferences;
        _orders = orders;
        _options = options;
    }

    public async Task<CreateOrderResult> HandleAsync(CreateOrderCommand command, CancellationToken cancellationToken)
    {
        if (command.Items is null)
        {
            throw new CreateOrderValidationException("At least one order item is required.");
        }

        if (command.CustomerId == Guid.Empty)
        {
            throw new CreateOrderValidationException("CustomerId is required.");
        }

        if (command.Items.Count == 0)
        {
            throw new CreateOrderValidationException("At least one order item is required.");
        }

        if (command.Items.Count > _options.MaximumItems)
        {
            throw new CreateOrderValidationException($"An order cannot contain more than {_options.MaximumItems} items.");
        }

        var duplicate = command.Items
            .GroupBy(item => item.ProductId)
            .FirstOrDefault(group => group.Count() > 1);

        if (duplicate is not null)
        {
            throw new CreateOrderValidationException("Duplicate ProductIds are not allowed.");
        }

        if (command.Items.Any(item => item.Quantity <= 0))
        {
            throw new CreateOrderValidationException("Quantity must be greater than zero.");
        }

        if (command.Items.Any(item => item.Quantity > _options.MaximumUnitsPerItem))
        {
            throw new CreateOrderValidationException($"Quantity cannot exceed {_options.MaximumUnitsPerItem} units.");
        }

        var customer = await _customerReferences.FindAsync(command.CustomerId, cancellationToken);
        if (customer is null)
        {
            throw new CustomerNotFoundException(command.CustomerId);
        }

        var productIds = command.Items.Select(item => item.ProductId).ToArray();
        var products = await _productReferences.FindAsync(productIds, cancellationToken);
        var productsById = products.ToDictionary(product => product.Id);

        foreach (var item in command.Items)
        {
            if (!productsById.ContainsKey(item.ProductId))
            {
                throw new ProductNotFoundException(item.ProductId);
            }

            if (productsById[item.ProductId].UnitPrice <= 0)
            {
                throw new CreateOrderValidationException($"Product {item.ProductId} has an invalid price.");
            }

            if (!string.Equals(productsById[item.ProductId].CurrencyCode, _options.CurrencyCode, StringComparison.OrdinalIgnoreCase))
            {
                throw new CreateOrderValidationException($"Product {item.ProductId} has an unsupported currency.");
            }
        }

        var pricedItems = command.Items
            .Select(item =>
            {
                var product = productsById[item.ProductId];
                return (item.ProductId, item.Quantity, product.UnitPrice, product.CurrencyCode);
            })
            .ToArray();

        var order = Order.Create(
            command.CustomerId,
            pricedItems,
            _options.MaximumItems,
            _options.MaximumUnitsPerItem);

        await _orders.CreateAsync(order, cancellationToken);

        return new CreateOrderResult(order.Id, order.Status, order.TotalAmount);
    }
}
