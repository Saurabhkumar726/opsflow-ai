---
name: dotnet-clean-architecture
description: Use this skill when designing, scaffolding, or refactoring .NET 10, ASP.NET Core Web API, EF Core, SignalR, or Hangfire features using Clean Architecture and SOLID principles.
---

# .NET Clean Architecture

## Layer Boundaries
- **Domain**: Entities, value objects, domain events, and domain exceptions. Zero external NuGet or infrastructure dependencies.
- **Application**: Use cases (commands/queries/services), DTOs, validation, and port interfaces (`IRepository`, `IVectorStore`, `ILlmClient`). Depends only on Domain.
- **Infrastructure**: EF Core `DbContext` (PostgreSQL/Npgsql), Redis cache, Hangfire job implementations, external AI SDKs, and SignalR dispatchers. Depends on Application.
- **API**: ASP.NET Core endpoints, middleware, auth policies, SignalR hubs, and DI composition root (`Program.cs`).

## Implementation Checklist
1. Inspect existing `.sln` and `.csproj` references to preserve project naming and folder conventions.
2. Define interfaces in Application and register implementations in Infrastructure DI extensions (`AddInfrastructure()`).
3. Propagate `CancellationToken` through all async controller/minimal API endpoints, handlers, EF Core queries, and HTTP calls.
4. Bind configuration via strongly typed `IOptions<T>` with `ValidateDataAnnotations().ValidateOnStart()`.
5. Run `dotnet build` and `dotnet test` to verify compilation and tests after changes.
