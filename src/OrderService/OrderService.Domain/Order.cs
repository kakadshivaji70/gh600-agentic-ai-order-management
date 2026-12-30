namespace OrderService.Domain;

public sealed class Order
{
    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public DateTimeOffset CreatedUtc { get; private set; }
    public ICollection<OrderItem> Items { get; private set; } = [];

    private Order()
    {
    }

    private Order(Guid customerId, string currencyCode)
    {
        Id = Guid.NewGuid();
        CustomerId = customerId;
        Status = OrderStatus.Pending;
        CurrencyCode = currencyCode;
        CreatedUtc = DateTimeOffset.UtcNow;
    }

    public static Order Create(
        Guid customerId,
        IReadOnlyCollection<(Guid ProductId, int Quantity, decimal UnitPrice, string CurrencyCode)> items,
        int maximumItems,
        int maximumUnitsPerItem)
    {
        if (customerId == Guid.Empty)
        {
            throw new ArgumentException("CustomerId is required.", nameof(customerId));
        }

        if (items.Count == 0)
        {
            throw new ArgumentException("At least one order item is required.", nameof(items));
        }

        if (items.Count > maximumItems)
        {
            throw new ArgumentException($"An order cannot contain more than {maximumItems} items.", nameof(items));
        }

        var uniqueProductIds = new HashSet<Guid>();
        var order = new Order(customerId, "INR");

        foreach (var (productId, quantity, unitPrice, currencyCode) in items)
        {
            if (productId == Guid.Empty)
            {
                throw new ArgumentException("ProductId is required.");
            }

            if (!uniqueProductIds.Add(productId))
            {
                throw new ArgumentException("Duplicate ProductIds are not allowed.");
            }

            if (quantity <= 0)
            {
                throw new ArgumentException("Quantity must be greater than zero.");
            }

            if (quantity > maximumUnitsPerItem)
            {
                throw new ArgumentException($"Quantity cannot exceed {maximumUnitsPerItem} units.");
            }

            if (unitPrice <= 0)
            {
                throw new ArgumentException("Product price must be greater than zero.");
            }

            if (!string.Equals(currencyCode, "INR", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Only INR is supported by the MVP.");
            }

            var orderItem = new OrderItem(productId, quantity, unitPrice, "INR");
            orderItem.SetOrderId(order.Id);
            order.Items.Add(orderItem);
        }

        checked
        {
            order.TotalAmount = decimal.Round(order.Items.Sum(item => item.LineTotal), 2, MidpointRounding.AwayFromZero);
        }

        return order;
    }
}
