using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrderService.Application;
using OrderService.Infrastructure;
using InfrastructureCustomerReference = OrderService.Infrastructure.CustomerReference;
using InfrastructureProductReference = OrderService.Infrastructure.ProductReference;

namespace OrderService.IntegrationTests;

public sealed class CreateOrderApiTests : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;
    private HttpClient _client = null!;

    public CreateOrderApiTests()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["Authentication:Scheme"] = "Test",
                        ["CreateOrder:MaximumItems"] = "100",
                        ["CreateOrder:MaximumUnitsPerItem"] = "100",
                        ["CreateOrder:CurrencyCode"] = "INR",
                        ["Database:SeedDevelopmentReferences"] = "false"
                    });
                });
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<OrderDbContext>>();
                    services.RemoveAll<IDbContextOptionsConfiguration<OrderDbContext>>();
                    services.RemoveAll<OrderDbContext>();
                    services.AddDbContext<OrderDbContext>(options =>
                        options
                            .UseInMemoryDatabase("CreateOrderTests")
                            .ConfigureWarnings(warnings =>
                                warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

                    services.RemoveAll<ICustomerReferenceRepository>();
                    services.RemoveAll<IProductReferenceRepository>();
                    services.RemoveAll<IOrderRepository>();
                    services.AddSingleton<ICustomerReferenceRepository, CustomerReferenceRepositoryFake>();
                    services.AddSingleton<IProductReferenceRepository, ProductReferenceRepositoryFake>();
                    services.AddScoped<IOrderRepository, OrderRepository>();
                });
            });
    }

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.EnsureCreatedAsync();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return _factory.DisposeAsync().AsTask();
    }

    [Fact]
    public async Task CreatesOrderAndPersistsSnapshotPrice()
    {
        using var request = CreateRequest(
            "00000000-0000-0000-0000-000000000001",
            "00000000-0000-0000-0000-000000000101",
            2);

        var response = await _client.SendAsync(request);

        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var order = await dbContext.Orders.Include(entity => entity.Items).SingleAsync();
        Assert.Equal(299.00m, order.TotalAmount);
        Assert.Equal(149.50m, order.Items.Single().UnitPrice);
    }

    [Fact]
    public async Task RejectsCrossCustomerRequestWithForbidden()
    {
        using var request = CreateRequest(
            "00000000-0000-0000-0000-000000000002",
            "00000000-0000-0000-0000-000000000101",
            1);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RejectsDuplicateProductIds()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
        {
            Content = JsonContent.Create(new
            {
                customerId = Guid.Parse("00000000-0000-0000-0000-000000000001"),
                items = new[]
                {
                    new { productId = Guid.Parse("00000000-0000-0000-0000-000000000101"), quantity = 1 },
                    new { productId = Guid.Parse("00000000-0000-0000-0000-000000000101"), quantity = 2 }
                }
            })
        };
        AddTestIdentity(request);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RejectsUnknownCustomer()
    {
        using var request = CreateRequest(
            "00000000-0000-0000-0000-000000000999",
            "00000000-0000-0000-0000-000000000101",
            1,
            "00000000-0000-0000-0000-000000000999");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private HttpRequestMessage CreateRequest(
        string customerId,
        string productId,
        int quantity,
        string authorizedCustomerId = "00000000-0000-0000-0000-000000000001")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
        {
            Content = JsonContent.Create(new
            {
                customerId = Guid.Parse(customerId),
                items = new[]
                {
                    new { productId = Guid.Parse(productId), quantity }
                }
            })
        };
        AddTestIdentity(request, authorizedCustomerId);
        return request;
    }

    private static void AddTestIdentity(
        HttpRequestMessage request,
        string customerId = "00000000-0000-0000-0000-000000000001")
    {
        request.Headers.Add("X-Test-User-Id", "test-user");
        request.Headers.Add("X-Test-Customer-Id", customerId);
    }

    private sealed class CustomerReferenceRepositoryFake : ICustomerReferenceRepository
    {
        public Task<Application.CustomerReference?> FindAsync(Guid customerId, CancellationToken cancellationToken)
        {
            Application.CustomerReference? customer =
                customerId == Guid.Parse("00000000-0000-0000-0000-000000000001")
                    ? new Application.CustomerReference(customerId)
                    : null;

            return Task.FromResult(customer);
        }
    }

    private sealed class ProductReferenceRepositoryFake : IProductReferenceRepository
    {
        private static readonly IReadOnlyCollection<Application.ProductReference> Products =
        [
            new Application.ProductReference(Guid.Parse("00000000-0000-0000-0000-000000000101"), 149.50m, "INR"),
            new Application.ProductReference(Guid.Parse("00000000-0000-0000-0000-000000000102"), 299.00m, "INR")
        ];

        public Task<IReadOnlyCollection<Application.ProductReference>> FindAsync(
            IReadOnlyCollection<Guid> productIds,
            CancellationToken cancellationToken)
        {
            IReadOnlyCollection<Application.ProductReference> matches =
                Products.Where(product => productIds.Contains(product.Id)).ToArray();
            return Task.FromResult(matches);
        }
    }
}
