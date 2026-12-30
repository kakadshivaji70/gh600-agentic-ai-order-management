namespace OrderService.Domain;

public sealed class OrderItem
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineTotal { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";

    private OrderItem()
    {
    }

    internal OrderItem(Guid productId, int quantity, decimal unitPrice, string currencyCode)
    {
        Id = Guid.NewGuid();
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        CurrencyCode = currencyCode;
        LineTotal = decimal.Round(unitPrice * quantity, 2, MidpointRounding.AwayFromZero);
    }

    internal void SetOrderId(Guid orderId)
    {
        OrderId = orderId;
    }
}
