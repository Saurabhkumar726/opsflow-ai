# OpsFlow AI

**AI-Powered Enterprise Service Management & Workflow Automation Platform**

Multi-tenant B2B SaaS platform built with **.NET 10** (Clean Architecture modular monolith), **React + TypeScript + Vite + Tailwind CSS**, **SQL Server Express** (`SAURABH\SQLEXPRESS` / `OpsFlowAI`) for local development, **Azure SQL Database** (planned production), **Redis**, **SignalR**, **Hangfire**, and controlled **AI/RAG** capabilities.

---

## Repository Structure

```text
OpsFlow AI/
├── frontend/                  # Independent React + TypeScript + Vite + Tailwind CSS app
├── backend/                   # Independent .NET 10 Clean Architecture solution (OpsFlow.sln)
│   ├── src/
│   │   ├── OpsFlow.API/
│   │   ├── OpsFlow.Application/
│   │   ├── OpsFlow.Domain/
│   │   └── OpsFlow.Infrastructure/
│   └── tests/
│       ├── OpsFlow.UnitTests/
│       └── OpsFlow.IntegrationTests/
├── docs/                      # Architecture, database, API, workflows, AI, security, deployment, roadmap
├── infrastructure/            # Docker, scripts, Azure IaC
├── .github/workflows/         # CI/CD pipelines
├── .agents/                   # OpsFlow AI Development Toolkit plugin
├── docker-compose.yml         # Local supporting services (Redis)
├── .gitignore
├── CHANGELOG.md
├── CONTRIBUTING.md
├── SECURITY.md
└── LICENSE
```

---

## Current Phase
**Phase 00 / Phase 01 — Architecture Planning & Repository Structure**  
See [docs/architecture/overview.md](docs/architecture/overview.md) for the initial architecture plan.
