namespace OrderService.Infrastructure;

public sealed class ProductReference
{
    public Guid Id { get; private set; }
    public decimal UnitPrice { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public bool IsActive { get; private set; }

    private ProductReference()
    {
    }

    public ProductReference(Guid id, decimal unitPrice, string currencyCode = "INR", bool isActive = true)
    {
        Id = id;
        UnitPrice = unitPrice;
        CurrencyCode = currencyCode;
        IsActive = isActive;
    }
}
