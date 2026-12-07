# OpsFlow AI — Initial Architecture Plan (Phase 00)

## 1. Architectural Style
- **Modular Monolith with Clean Architecture**
  - `OpsFlow.Domain`: Entities, value objects, enums, domain rules, and domain events (zero external dependencies).
  - `OpsFlow.Application`: Use cases, DTOs, FluentValidation validators, Mapster mappings, and service/repository/AI interfaces.
  - `OpsFlow.Infrastructure`: EF Core (`Microsoft.EntityFrameworkCore.SqlServer`), Redis cache, SignalR, Hangfire, Azure Blob Storage, and AI/vector-store adapters.
  - `OpsFlow.API`: ASP.NET Core Web API endpoints (`/api/v1`), JWT/RBAC authorization, middleware, Swagger/OpenAPI, and DI composition root.
- **Dependency Direction:** `API -> Application -> Domain`, with `Infrastructure -> Application -> Domain`.

## 2. Database & Multi-Tenancy Strategy
- **Local Database:** Microsoft SQL Server Express (`SAURABH\SQLEXPRESS`, database `OpsFlowAI`), keeping `HireFlowDb` separate and untouched.
- **Production Database (Planned):** Azure SQL Database.
- **Vector Search (RAG):** Abstracted behind a provider-neutral vector-store interface (`IVectorStore`); provider selection is deferred to the RAG phase (Phase 19).
- **Multi-Tenancy:** Organization-level isolation via `OrganizationId` across EF Core queries, Redis cache keys, SignalR groups, and Hangfire jobs.

## 3. Frontend Architecture (`frontend/`)
- Independent React + TypeScript + Vite + Tailwind CSS application (`opsflow-web`).
- TanStack Query (server state), Zustand (client state), React Hook Form + Zod, Axios, Recharts, Framer Motion, Lucide React, and React Flow (visual workflow builder).
