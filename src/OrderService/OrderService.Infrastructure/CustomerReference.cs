namespace OrderService.Infrastructure;

public sealed class CustomerReference
{
    public Guid Id { get; private set; }
    public bool IsActive { get; private set; }

    private CustomerReference()
    {
    }

    public CustomerReference(Guid id, bool isActive = true)
    {
        Id = id;
        IsActive = isActive;
    }
}
