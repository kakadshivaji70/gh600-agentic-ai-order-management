# Issue #1: Implement Create Order API - Revised Architecture Plan

## Purpose

This is the architect-reviewed implementation plan for
[kakadshivaji70/gh600-agentic-ai-order-management#1](https://github.com/kakadshivaji70/gh600-agentic-ai-order-management/issues/1).

This is planning-only documentation. No application code or implementation files
are included in this plan.

## Decision Classification

### Approved requirements

- Implement `POST /api/orders`.
- Accept `CustomerId` and a list of order items.
- Validate the customer, product IDs and quantities.
- Calculate totals using server-side product prices.
- Persist the order and order items atomically.
- Return `OrderId`, `OrderStatus` and `TotalAmount`.
- Use decimal arithmetic for monetary calculations.
- Keep Inventory, Payment, Notification and Angular outside Issue #1.
- Do not access another microservice's database.
- Do not use distributed transactions or asynchronous messaging for this MVP.

### Proposed MVP assumptions

- Seed local Customer and Product reference data in the Order Service.
- Use `Guid` identifiers.
- Use `Pending` as the initial order status.
- Reject duplicate Product IDs.
- Use configurable maximum item count and quantity.
- Reject zero and negative product prices.
- Assume one currency for the MVP.
- Store the product price snapshot on every order item.
- Use JWT Bearer authentication with a local test identity provider for development.
- Do not implement idempotency keys in the MVP.

### Decisions requiring human approval

- Final maximum item count and quantity.
- Whether a zero price is permitted.
- Currency and monetary precision.
- Identity provider and claim names.
- HTTP status code for unknown Customer/Product references.
- Target framework and deployment runtime.
- SQL Server test infrastructure.
- Production authorization policy details.

## 1. Requirements and Acceptance Criteria

### Functional requirements

1. Accept `CustomerId` and a list of order items.
2. Validate the customer.
3. Validate product IDs and quantities.
4. Calculate the total from server-side prices.
5. Persist the Order and OrderItems.
6. Return `OrderId`, `OrderStatus` and `TotalAmount`.

### Acceptance criteria

- A valid request creates and persists an order.
- Invalid customer, product or quantity requests are rejected.
- Totals are calculated correctly.
- The API returns appropriate HTTP status codes.
- Unit and integration tests pass.
- The implementation follows repository architecture and security requirements.

## 2. Existing Architecture and Reusable Components

### Existing documentation

- [Architecture baseline](./architecture-baseline.md)
- [Security policy](../security/security-policy.md)
- [Copilot instructions](../../.github/copilot-instructions.md)

The architecture baseline establishes ASP.NET Core, C#, SQL Server,
microservices, dependency injection, REST communication and API/application/
infrastructure separation.

### Missing components

The repository does not currently contain:

- A .NET solution or C# project.
- C# source code.
- EF Core database context or migrations.
- Customer or Product services.
- Authentication or authorization infrastructure.
- Repositories or application handlers.
- Test projects.
- CI/CD workflows.
- SQL Server provisioning.

No existing application components are available to reuse.

## 3. Customer and Product Data Strategy

### Development MVP

The MVP will use seeded local reference data owned by the Order Service:

- `CustomerReferences`
- `ProductReferences`

Repository interfaces isolate the application from reference-data implementation:

- `ICustomerRepository`
- `IProductRepository`

The local implementations simulate external Customer and Product services.
They must provide only the operations needed by order creation:

- Locate a customer by identifier.
- Locate products by identifier.
- Read each product's server-side price.

The reference data can be seeded through EF Core seed data or an approved
development database initialization mechanism.

### Future service integration

The repository interfaces can later be implemented with HTTP API clients:

- `HttpCustomerRepository`
- `HttpProductRepository`

Application and domain code should not depend directly on EF Core or HTTP
implementation details.

Customer and Product integration should include:

- Configured base URLs.
- Timeouts.
- Safe retry behavior.
- Cancellation.
- Structured failure mapping.
- Dependency health checks where useful.

No implementation in this MVP may directly query another microservice's
database.

## 4. Authentication and Authorization

### Development authentication

Use ASP.NET Core JWT Bearer authentication with a local test identity provider.
Development configuration must provide issuer, audience and signing-key
configuration through user secrets or test configuration, never source control.

Development tests must cover:

- No authentication.
- Invalid or missing token.
- Valid authorized user.
- Valid user requesting another customer's order.

### Production authentication

Production authentication is a deployment requirement.

The deployment must provide:

- A supported identity provider.
- Valid issuer and audience.
- HTTPS.
- Token validation.
- Secure secret management.
- Least-privilege authorization.

Before creating an order, production authorization must ensure the authenticated
principal is allowed to create an order for the requested `CustomerId`.

The authorization policy may use an ownership claim, customer membership claim,
organization claim or approved role, depending on the selected identity platform.
Claim names and policy rules require human approval.

## 5. Proposed Project Structure

Retain the four-project structure only where responsibilities justify it:

```text
src/OrderService/
  OrderService.Api/
  OrderService.Application/
  OrderService.Domain/
  OrderService.Infrastructure/

tests/
  OrderService.UnitTests/
  OrderService.IntegrationTests/
```

Project responsibilities:

- `OrderService.Domain`
  - `Order`
  - `OrderItem`
  - `OrderStatus`
  - Domain validation
  - Decimal total calculation
- `OrderService.Application`
  - `CreateOrderCommand`
  - `CreateOrderHandler`
  - `ICustomerRepository`
  - `IProductRepository`
  - `IOrderRepository`
- `OrderService.Infrastructure`
  - EF Core `DbContext`
  - Entity configurations
  - Seeded customer/product repositories
  - Order persistence
  - Migrations
- `OrderService.Api`
  - `POST /api/orders`
  - Request/response DTOs
  - Authentication and authorization
  - `ProblemDetails` mapping

Avoid generic repositories, extensive command frameworks or unneeded mapping
layers unless clear implementation requirements justify them.

Inventory, Payment, Notification and Angular components remain outside this issue.

## 6. API Design

### Endpoint

`POST /api/orders`

### Request DTO

```json
{
  "customerId": "00000000-0000-0000-0000-000000000001",
  "items": [
    {
      "productId": "00000000-0000-0000-0000-000000000101",
      "quantity": 2
    }
  ]
}
```

Recommended types:

- `CustomerId`: `Guid`
- `Items`: non-empty collection
- `ProductId`: `Guid`
- `Quantity`: `int`

### Response DTO

```json
{
  "orderId": "00000000-0000-0000-0000-000000000201",
  "orderStatus": "Pending",
  "totalAmount": 123.45
}
```

### HTTP status codes

- `201 Created`: order successfully persisted.
- `400 Bad Request`: malformed or invalid request.
- `401 Unauthorized`: authentication missing or invalid.
- `403 Forbidden`: authenticated principal cannot create for the customer.
- `404 Not Found`: unknown customer or product.
- `500 Internal Server Error`: unexpected failure.

All errors should use consistent RFC-style `ProblemDetails` responses without
stack traces or sensitive internals.

## 7. Validation and Business Rules

### Customer validation

- Reject an empty/default GUID.
- Resolve the customer through `ICustomerRepository`.
- Verify authorization for the resolved/requested customer.
- Reject unknown customers according to the approved status-code policy.

### Product validation

- Reject an empty/default product GUID.
- Resolve all products through `IProductRepository`.
- Ignore request-supplied prices.
- Read product prices from server-side reference data.

### Quantity and item limits

- Quantity must be a positive integer.
- Negative and zero quantities are rejected.
- Duplicate Product IDs are rejected for the MVP.
- Maximum quantity and item count must come from configuration.
- Proposed defaults, pending approval:
  - 100 units per item.
  - 100 items per order.
- Use overflow checks before quantity multiplication and total summation.

### Zero-price handling

The proposed MVP rule is that zero or negative product prices are rejected.
This avoids creating free or corrupted orders. Human approval is required
before finalizing whether zero-price products are explicitly supported.

### Currency

The proposed MVP assumes a single currency: USD.

The database and DTO should retain a currency code or document that all persisted
amounts use USD. Currency conversion and multiple-currency support are outside
Issue #1.

## 8. Server-Side Pricing and Price Snapshots

- Use `decimal`, never `double` or `float`.
- Read each product price server-side.
- Multiply `UnitPrice * Quantity`.
- Sum line totals to produce `OrderTotal`.
- Store `UnitPrice`, `LineTotal` and `CurrencyCode` on `OrderItem`.
- Store `TotalAmount` and `CurrencyCode` on `Order`.
- A later product-price change must not change an existing order.
- Apply rounding only at the documented currency precision boundary.
- Proposed precision: `decimal(18,2)`, pending approval.

No discounts, taxes, shipping or payment calculations are included.

## 9. Idempotency

The MVP will not implement an idempotency key.

Limitations:

- A retry or replay may create a duplicate order.
- Two concurrent requests may create separate orders.
- Client retry behavior must not be assumed to be safe.

Idempotency could be added later with:

- A unique idempotency key.
- Persisted key-to-order mapping.
- Concurrency handling.
- Expiration policy.
- Safe replay behavior.

This is not required by the approved Issue #1 acceptance criteria.

## 10. Transaction Boundaries

### Remote/local validation

Customer and Product validation must occur before the Order Service database
transaction:

1. Authenticate the principal.
2. Validate authorization for the requested customer.
3. Validate request shape and configured limits.
4. Resolve the customer.
5. Resolve products and prices.
6. Calculate the total.

No Customer or Product remote call will occur inside the order database
transaction.

### Persistence transaction

The Order Service must begin one local database transaction to atomically:

1. Insert or update the order aggregate.
2. Insert all OrderItems.
3. Commit both together.

Failure before commit must roll back the Order and all OrderItems.

No distributed transaction will span microservices or external services.

## 11. Database Design

### Orders

- `Id`: unique identifier, primary key.
- `CustomerId`: unique identifier.
- `Status`: string or constrained enum mapping.
- `CurrencyCode`: string.
- `TotalAmount`: `decimal(18,2)`.
- `CreatedUtc`: UTC timestamp.
- Optional concurrency token.

### OrderItems

- `Id`: unique identifier, primary key.
- `OrderId`: foreign key.
- `ProductId`: unique identifier.
- `Quantity`: positive integer.
- `UnitPrice`: `decimal(18,2)`.
- `LineTotal`: `decimal(18,2)`.
- `CurrencyCode`: string.

### EF Core requirements

- One-to-many relationship between Orders and OrderItems.
- Cascade deletion only within the order aggregate.
- Parameterized EF Core queries.
- Indexes for `CustomerId`, `OrderId` and `ProductId`.
- Database constraints for positive quantities where supported.

## 12. Unit and Integration Tests

### Unit tests

- Valid order creates `Pending` status and correct total.
- Authorization permits the authenticated customer's order.
- Authorization rejects a different CustomerId.
- Missing authorization rejects order creation.
- Empty items collection is rejected.
- Item count above the configured maximum is rejected.
- Quantity zero is rejected.
- Quantity negative is rejected.
- Quantity above the configured maximum is rejected.
- Duplicate Product IDs are rejected.
- Unknown customer is rejected.
- Unknown product is rejected.
- Zero price is rejected.
- Negative price is rejected.
- Server-side price is used instead of request price.
- Decimal line totals are preserved.
- Decimal order total is correct.
- Price snapshots are retained.
- Database failure maps to the approved application error.

### Integration tests

- Valid request returns `201 Created`.
- `Location` header identifies `/api/orders/{orderId}`.
- Response contains order ID, status and persisted total.
- Database contains one Order and the correct OrderItems.
- Persisted UnitPrices match server-side reference prices.
- Changing a product price later does not alter an existing order.
- Transaction rolls back all OrderItems if a persistence step fails.
- Malformed JSON returns `400 Bad Request`.
- Invalid quantities return `400 Bad Request`.
- Unknown customer returns the approved status.
- Unknown product returns the approved status.
- Missing or invalid authentication returns `401 Unauthorized`.
- Cross-customer request returns `403 Forbidden`.
- Oversized payload or item collection is rejected.
- Cancellation and timeout behavior are covered where practical.

Integration tests should use SQL Server or a disposable SQL Server test
container. Docker and test infrastructure require approval.

## 13. Security Risks and Mitigations

| Risk | Mitigation |
|---|---|
| Price tampering | Exclude prices from the request and read server-side prices |
| Cross-customer order creation | Enforce authorization before validation or persistence |
| Customer impersonation | Validate ownership or customer membership claims |
| SQL injection | Use EF Core parameterization |
| Sensitive logging | Log identifiers and operational fields only |
| Over-posting | Separate request DTOs from domain entities |
| Payload abuse | Enforce body size and item-count limits |
| Integer or decimal overflow | Validate bounds and use checked arithmetic |
| Database inconsistency | Use one local transaction |
| Enumeration | Return only required customer/product information |
| Dependency vulnerabilities | Run vulnerability analysis |
| Unexpected exceptions | Map to generic `ProblemDetails` |

## 14. .NET Framework Evaluation

No .NET project or `global.json` exists, so a target framework has not been
selected.

Environment read-only evaluation found:

- Installed SDK: `11.0.101`
- Installed .NET runtimes:
  - .NET 10.0.16
  - .NET 11.0.1
- ASP.NET Core runtimes:
  - 10.0.16
  - 11.0.1
- No `global.json`.

SDK 11 is installed, but this does not establish deployment compatibility.
The target framework must remain unresolved until the deployment runtime,
CI runtime and supported framework policy are confirmed.

Do not silently choose `net11.0`, `net10.0` or another framework. Before
implementation, verify:

```powershell
dotnet --version
dotnet --list-sdks
dotnet --info
```

## 15. Dependencies and Assumptions

### Dependencies

- Approved .NET SDK and target framework.
- EF Core SQL Server package.
- SQL Server local instance or test container.
- Test framework.
- Identity provider or test JWT issuer.
- Seeded Customer and Product reference data.
- EF Core migration tooling.
- CI security controls.

### Assumptions

- Identifiers are GUIDs.
- Quantities are positive integers.
- The initial status is `Pending`.
- The MVP uses USD.
- One Order belongs to one Customer.
- Inventory reservation is outside Issue #1.
- Payment and notification behavior are outside Issue #1.
- The endpoint is synchronous.

## 16. Implementation Sequence

1. Obtain approval for authentication, authorization, limits and currency.
2. Verify SDK and deployment framework compatibility.
3. Create the solution and four projects.
4. Add domain models and order status.
5. Implement domain validation and decimal totals.
6. Implement application commands and repository interfaces.
7. Add seeded Customer/Product repositories.
8. Configure EF Core and persistence.
9. Add the initial migration.
10. Implement authentication and authorization.
11. Implement `POST /api/orders`.
12. Add centralized validation and `ProblemDetails`.
13. Add unit and integration tests.
14. Run build, test and security validation.
15. Review architecture and policy compliance.

## 17. Validation Commands

```powershell
dotnet --version
dotnet --list-sdks
dotnet restore
dotnet build <solution>.sln --configuration Release
dotnet test <solution>.sln --configuration Release
dotnet format <solution>.sln --verify-no-changes
dotnet list <solution>.sln package --vulnerable --include-transitive
```

Planned EF Core commands:

```powershell
dotnet ef migrations add InitialCreate --project src/OrderService/OrderService.Infrastructure --startup-project src/OrderService/OrderService.Api
dotnet ef database update --project src/OrderService/OrderService.Infrastructure --startup-project src/OrderService/OrderService.Api
```

## 18. Security Validation

Before implementation approval:

- Confirm production identity and authorization policy.
- Verify framework deployment compatibility.
- Verify customer and product data strategy.
- Review dependencies for vulnerabilities.
- Confirm that no request-supplied price is accepted.
- Confirm no cross-service database access is introduced.
- Confirm no sensitive values enter logs.

## Implementation Checklist

- [ ] Approve API contract and status codes.
- [ ] Approve seeded local reference-data MVP.
- [ ] Approve future Customer/Product API integration strategy.
- [ ] Approve authentication and authorization policy.
- [ ] Approve maximum quantity and item count.
- [ ] Approve zero-price behavior.
- [ ] Approve currency and decimal precision.
- [ ] Approve duplicate Product ID behavior.
- [ ] Approve idempotency limitation.
- [ ] Verify target framework and deployment compatibility.
- [ ] Select SQL Server test infrastructure.
- [ ] Create solution and projects.
- [ ] Implement domain and application logic.
- [ ] Implement EF Core persistence and migrations.
- [ ] Implement the API and authorization.
- [ ] Add unit and integration tests.
- [ ] Run build and test validation.
- [ ] Run dependency and security validation.
- [ ] Review architecture and security compliance.

## Human Approval Required

Implementation must not start until the reviewer approves:

- Customer and Product MVP data strategy.
- Authentication and authorization.
- Maximum quantity and item count.
- Zero-price behavior.
- Currency and decimal precision.
- Target framework and deployment runtime.
- SQL Server test infrastructure.
- Transaction and idempotency decisions.
