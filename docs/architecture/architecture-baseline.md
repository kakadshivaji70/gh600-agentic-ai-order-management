@'
# Architecture Baseline

## 1. Project Overview
An enterprise-style Order Management System used to demonstrate agentic AI
development practices and microservices architecture.

## 2. Planned Components

| Component | Responsibility |
|---|---|
| API Gateway | Single entry point and request routing |
| Order Service | Create and manage customer orders |
| Inventory Service | Manage product stock and reservations |
| Payment Service | Handle payment operations |
| Notification Service | Send order-related notifications |
| Angular Client | User-facing application |

## 3. Backend Standards
- ASP.NET Core Web API using C#.
- Clear separation of API, application and infrastructure responsibilities.
- Dependency injection.
- DTOs for API contracts.
- Centralized validation and error handling.
- Unit and integration testing.

## 4. Data Ownership
Each microservice owns its data and controls access to it.
Other services must not directly access another service's database.

## 5. Communication
- REST for synchronous communication.
- Asynchronous messaging when business requirements justify it.
- Define timeouts, failure handling and retry behavior.
- Avoid distributed transactions where possible.

## 6. Quality Attributes
- Maintainability
- Security
- Observability
- Testability
- Scalability
- Reliability

## 7. Architecture Evolution
Start with a small working foundation and introduce additional services
incrementally. Every significant architecture change must be documented
and reviewed.
'@ | Set-Content "docs/architecture/architecture-baseline.md" -Encoding utf8