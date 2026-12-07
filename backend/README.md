# OpsFlow AI — Backend (.NET 10 Clean Architecture)

Modular-monolith ASP.NET Core Web API following Clean Architecture:
- `src/OpsFlow.Domain` — Entities, value objects, enums, domain rules and events.
- `src/OpsFlow.Application` — Use cases, DTOs, validators, interfaces, and orchestration.
- `src/OpsFlow.Infrastructure` — EF Core (SQL Server Express `SAURABH\SQLEXPRESS` / `OpsFlowAI`), Redis, SignalR, Hangfire, Blob Storage, and AI provider integrations.
- `src/OpsFlow.API` — HTTP endpoints, middleware, auth/RBAC, Swagger/OpenAPI, and DI composition root.
- `tests/OpsFlow.UnitTests` — Isolated domain/application unit tests.
- `tests/OpsFlow.IntegrationTests` — API, database, auth, and tenant-isolation integration tests.
