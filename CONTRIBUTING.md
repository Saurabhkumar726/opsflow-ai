# Contributing to OpsFlow AI

## Branch Strategy
- `main` — stable production-ready branch
- `develop` — active integration branch
- `feature/*` — new features
- `bugfix/*` — bug fixes
- `release/*` — release preparation

## Commit Convention
Use conventional prefixes:
`feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`, `perf:`, `security:`

## Engineering Standards
- Follow Clean Architecture (`API -> Application -> Domain`, with `Infrastructure` implementing abstractions).
- Enforce organization-level multi-tenancy (`OrganizationId`) and RBAC/permission checks on all endpoints and AI tools.
- Never commit `.env` files, API keys, passwords, or connection strings.
- Include unit, integration, or Playwright tests for new functionality.
