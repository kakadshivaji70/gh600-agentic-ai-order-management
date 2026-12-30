using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OrderService.Api.Security;
using OrderService.Application;
using OrderService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var authenticationScheme = builder.Environment.IsEnvironment("Testing")
    ? "Test"
    : builder.Configuration["Authentication:Scheme"] ?? "Bearer";

if (!string.Equals(authenticationScheme, "Test", StringComparison.OrdinalIgnoreCase) &&
    builder.Environment.IsProduction())
{
    if (string.IsNullOrWhiteSpace(builder.Configuration["Authentication:Authority"]) ||
        string.IsNullOrWhiteSpace(builder.Configuration["Authentication:Audience"]) ||
        string.IsNullOrWhiteSpace(builder.Configuration["Authentication:Issuer"]))
    {
        throw new InvalidOperationException(
            "Production authentication requires Authority, Audience and Issuer configuration.");
    }
}

if (string.Equals(authenticationScheme, "Test", StringComparison.OrdinalIgnoreCase))
{
    if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"))
    {
        throw new InvalidOperationException("Test authentication cannot be enabled outside Development or Testing.");
    }

    builder.Services
        .AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = "Test";
            options.DefaultChallengeScheme = "Test";
        })
        .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, TestAuthenticationHandler>(
            "Test",
            _ => { });
}
else
{
    builder.Services
        .AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = "Bearer";
            options.DefaultChallengeScheme = "Bearer";
        })
        .AddJwtBearer("Bearer", options =>
        {
            options.Authority = builder.Configuration["Authentication:Authority"];
            options.Audience = builder.Configuration["Authentication:Audience"];
            options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidIssuer = builder.Configuration["Authentication:Issuer"],
                ValidAudience = builder.Configuration["Authentication:Audience"]
            };
        });
}

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CreateOrder", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.AddRequirements(new CustomerAuthorizationRequirement());
    });
});

builder.Services.AddSingleton<IAuthorizationHandler, CustomerAuthorizationHandler>();

var connectionString = builder.Configuration.GetConnectionString("OrderDatabase")
    ?? throw new InvalidOperationException("ConnectionStrings:OrderDatabase is required.");

builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlServer(connectionString));

var createOrderOptions = builder.Configuration.GetSection(CreateOrderOptions.SectionName).Get<CreateOrderOptions>()
    ?? new CreateOrderOptions();

builder.Services.AddSingleton(createOrderOptions);
builder.Services.AddScoped<ICustomerReferenceRepository, CustomerReferenceRepository>();
builder.Services.AddScoped<IProductReferenceRepository, ProductReferenceRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<CreateOrderHandler>();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (app.Environment.IsDevelopment() &&
    builder.Configuration.GetValue<bool>("Database:SeedDevelopmentReferences"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    await DevelopmentReferenceSeeder.SeedAsync(dbContext, CancellationToken.None);
}

app.Run();

public partial class Program;
