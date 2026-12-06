---
name: docker-development
description: Use this skill when creating or updating Dockerfiles, docker-compose.yml, .dockerignore, or local container setups for .NET 10, React, PostgreSQL (pgvector), and Redis.
---

# Docker Development

## Container Standards
1. **Multi-Stage Builds**:
   - `.NET 10`: Build/publish with `mcr.microsoft.com/dotnet/sdk:10.0`, run on `mcr.microsoft.com/dotnet/aspnet:10.0` as a non-root user.
   - `Frontend`: Build Vite assets in `node:22-alpine`, serve static assets cleanly (e.g., `nginx:alpine` non-root).
2. **Docker Compose Local Stack**:
   - PostgreSQL with `pgvector/pgvector:pg17` (or pinned pgvector tag) + healthcheck (`pg_isready`).
   - Redis (`redis:7-alpine`) + healthcheck (`redis-cli ping`).
   - Use `.env.example` for documented variables and `.dockerignore` to exclude `bin/`, `obj/`, `node_modules/`, and `.env`.
3. **Validation**: Run `docker compose config` to validate compose syntax before starting services.
