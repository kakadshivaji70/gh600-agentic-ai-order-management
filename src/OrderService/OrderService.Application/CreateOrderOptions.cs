namespace OrderService.Application;

public sealed class CreateOrderOptions
{
    public const string SectionName = "CreateOrder";

    public int MaximumItems { get; init; } = 100;
    public int MaximumUnitsPerItem { get; init; } = 100;
    public string CurrencyCode { get; init; } = "INR";
}
