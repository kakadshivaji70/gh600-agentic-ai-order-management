using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OrderService.Domain;

namespace OrderService.Infrastructure;

public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<CustomerReference> CustomerReferences => Set<CustomerReference>();
    public DbSet<ProductReference> ProductReferences => Set<ProductReference>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<Order>();
        order.ToTable("Orders");
        order.HasKey(entity => entity.Id);
        order.Property(entity => entity.CustomerId).IsRequired();
        order.Property(entity => entity.Status)
            .HasConversion(new EnumToStringConverter<OrderStatus>())
            .HasMaxLength(32)
            .IsRequired();
        order.Property(entity => entity.CurrencyCode).HasMaxLength(3).IsRequired();
        order.Property(entity => entity.TotalAmount).HasPrecision(18, 2);
        order.Property(entity => entity.CreatedUtc).IsRequired();
        order.HasMany(entity => entity.Items)
            .WithOne()
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        var item = modelBuilder.Entity<OrderItem>();
        item.ToTable("OrderItems");
        item.HasKey(entity => entity.Id);
        item.Property(entity => entity.OrderId).IsRequired();
        item.Property(entity => entity.ProductId).IsRequired();
        item.Property(entity => entity.Quantity).IsRequired();
        item.Property(entity => entity.UnitPrice).HasPrecision(18, 2);
        item.Property(entity => entity.LineTotal).HasPrecision(18, 2);
        item.Property(entity => entity.CurrencyCode).HasMaxLength(3).IsRequired();

        var customer = modelBuilder.Entity<CustomerReference>();
        customer.ToTable("CustomerReferences");
        customer.HasKey(entity => entity.Id);
        customer.Property(entity => entity.IsActive).IsRequired();

        var product = modelBuilder.Entity<ProductReference>();
        product.ToTable("ProductReferences");
        product.HasKey(entity => entity.Id);
        product.Property(entity => entity.UnitPrice).HasPrecision(18, 2);
        product.Property(entity => entity.CurrencyCode).HasMaxLength(3).IsRequired();
        product.Property(entity => entity.IsActive).IsRequired();
    }
}
