# OpsFlow AI Development Toolkit

A project-specific Antigravity plugin (`opsflow-ai-devkit`) tailored for the **OpsFlow AI** technology stack:
- **Backend:** C#, .NET 10, ASP.NET Core Web API, EF Core, SignalR, Hangfire
- **Frontend:** React, TypeScript, Vite, Tailwind CSS (light & dark themes)
- **Data & Cache:** PostgreSQL (`pgvector`), Redis
- **AI:** LLM integrations, RAG, embeddings, vector search, tool calling
- **Infrastructure & Cloud:** Docker, Docker Compose, GitHub Actions, Microsoft Azure

---

## 1. Plugin Architecture & Usage

Installed inside the workspace at `.agents/plugins/opsflow-ai-devkit/` so Antigravity discovers it automatically for this repository without modifying global `~/.gemini/config/`.

```text
.agents/plugins/opsflow-ai-devkit/
├── plugin.json                  # Plugin manifest
├── README.md                    # Documentation (this file)
├── mcp_config.json              # Active MCP servers (Context7, Playwright, GitHub)
├── mcp_config.template.json     # Full 8-server planned MCP template
├── hooks.json                   # Lifecycle hooks (PreToolUse, PostToolUse, Stop)
├── rules/
│   └── AGENTS.md                # Always-on workspace engineering & safety rules
├── agents/                      # 8 specialized subagents
├── skills/                      # 12 on-demand development skills
└── scripts/                     # PowerShell safety/quality hook & test scripts
```

Manage or toggle the plugin in Antigravity's **Customizations** UI (`opsflow-ai-devkit`).

---

## 2. Available Subagents & Responsibilities

Invoke any subagent by asking Antigravity to delegate by role or name (e.g., *"Use `backend-architect` to design the workflow API"* or *"Have `code-review` audit this diff"*):

| Agent Name | File | Responsibility & Tool Scope |
| :--- | :--- | :--- |
| `backend-architect` | `agents/backend-architect.md` | .NET 10, ASP.NET Core Web API, EF Core, SignalR, Hangfire, Clean Architecture (Read/Write) |
| `frontend-developer` | `agents/frontend-developer.md` | React, TypeScript, Vite, Tailwind CSS, accessible & responsive light/dark UI (Read/Write) |
| `database-engineer` | `agents/database-engineer.md` | PostgreSQL schemas, `pgvector` HNSW/IVFFlat indexes, SQL tuning, safe migrations (Read/Write) |
| `ai-engineer` | `agents/ai-engineer.md` | LLM integrations, RAG pipelines, embeddings, hybrid search, tool calling (Read/Write) |
| `qa-automation` | `agents/qa-automation.md` | xUnit, `WebApplicationFactory`, Vitest, Playwright E2E tests (Read/Write) |
| `devops-engineer` | `agents/devops-engineer.md` | Docker, Docker Compose, GitHub Actions CI/CD, Microsoft Azure IaC (Read/Write) |
| `security-engineer` | `agents/security-engineer.md` | AuthN/AuthZ, JWT/OIDC, RBAC, secrets hygiene, OWASP audits (Read-Only) |
| `code-review` | `agents/code-review.md` | SOLID principles, Clean Architecture boundaries, performance, test coverage (Read-Only) |

---

## 3. Development Skills (`skills/*/SKILL.md`)

Skills load progressively on demand when relevant:
- `dotnet-clean-architecture` — .NET 10 Clean Architecture layer boundaries and DI patterns.
- `react-component-development` — Strict TypeScript, Tailwind light/dark theme parity, accessibility.
- `rest-api-design` — Resource-oriented endpoints, `ProblemDetails`, pagination, validation, OpenAPI.
- `postgresql-optimization` — `EXPLAIN (ANALYZE, BUFFERS)`, indexing, N+1 prevention, parameterized SQL.
- `pgvector-rag-implementation` — Document chunking, `vector(N)` columns, HNSW indexes, RRF hybrid search.
- `ai-agent-development` — `ILlmClient` abstraction, tool schemas, SignalR streaming, prompt-injection defenses.
- `secure-auth-rbac` — JWT/OIDC, policy-based RBAC, SignalR hub auth, Key Vault / `user-secrets`.
- `playwright-testing` — Resilient role/label locators, deterministic assertions, light/dark viewport checks.
- `docker-development` — Multi-stage .NET 10 / Vite Dockerfiles, `pgvector` + Redis Compose stack.
- `azure-deployment` — Azure Container Apps, PostgreSQL Flexible Server, Redis, Key Vault, Bicep.
- `github-actions-cicd` — Build/test/lint/audit CI workflows with OIDC federated credentials.
- `code-review-debugging` — Structured PR review and root-cause debugging workflows.

---

## 4. MCP Integrations & Connection Status

### Configured Active Servers (`mcp_config.json`)

| Server ID | Endpoint / Command | Status | Notes |
| :--- | :--- | :--- | :--- |
| `opsflow-context7` | `"url": "https://mcp.context7.com/mcp"` | **Connected & Verified** | Verified `resolve-library-id` and `query-docs` for React, .NET, and PostgreSQL. |
| `opsflow-playwright` | `npx -y @playwright/mcp@latest` | **Connected & Verified** | Exposes 23 browser automation tools; verified `browser_navigate` and `browser_close`. |
| `opsflow-github` | `"url": "https://api.githubcopilot.com/mcp/readonly"` | **Configured — Awaiting Authentication** | Uses GitHub's official read-only hosted endpoint. Not yet mounted/authenticated in runtime; complete GitHub OAuth sign-in in **Additional Options (...) > MCP Servers** before verifying tools. |

### Planned Optional Integrations (`mcp_config.template.json`)

These integrations are **planned only** and are **not** active in `mcp_config.json`. Copy entries into `mcp_config.json` only after provisioning the required runtime/credentials and verifying least-privilege access:

| Server ID | Implementation | Required Environment Variables / Auth | Security Posture |
| :--- | :--- | :--- | :--- |
| `opsflow-postgres` | `uvx pgsql-mcp-server --dsn ${OPSFLOW_POSTGRES_READONLY_DSN}` | `OPSFLOW_POSTGRES_READONLY_DSN` | Dedicated **read-only** PostgreSQL role (`SELECT` only) |
| `opsflow-redis` | `uvx --from redis-mcp-server@latest redis-mcp-server --url ${OPSFLOW_REDIS_URL}` | `OPSFLOW_REDIS_URL` | Restricted / non-production diagnostics access |
| `opsflow-azure` | `npx -y @azure/mcp@latest server start --read-only` | Azure CLI / Entra ID (`az login`) | `--read-only` flag enforced; Reader role |
| `opsflow-sentry` | `"url": "https://mcp.sentry.dev/mcp"` | Sentry OAuth / token | Read-only issue & performance inspection |
| `opsflow-docker` | `docker mcp gateway run` | Docker Desktop + MCP Toolkit on `PATH` | Controlled local container inspection |

> **Secrets Rule:** Never store API keys, PATs, passwords, or connection strings in `mcp_config.json` or any tracked file.

### Verifying MCP Connections
1. Open **Additional Options (...) > MCP Servers** in Antigravity to inspect connection state or complete OAuth sign-in (e.g., for `opsflow-github`).
2. Verify `opsflow-context7` with a documentation lookup (`resolve-library-id` + `query-docs`).
3. Verify `opsflow-playwright` with a harmless `browser_navigate` + `browser_close` check.

---

## 5. Security Rules, Hooks & Testing

### Engineering & Safety Rules (`rules/AGENTS.md`)
- Inspect existing files before editing; preserve existing functionality; never delete files without approval.
- Follow SOLID, Clean Architecture, secure coding practices, and responsive light/dark UI standards.
- Never expose environment variables or secrets.
- Never push/merge GitHub changes, deploy to production, or execute destructive database operations without explicit user approval.

### Lifecycle Hooks (`hooks.json`)
- **`opsflow-safety-gate` (`PreToolUse` on `run_command`, enabled):** Enforces explicit user approval (`force_ask`) for:
  - `git push`, `git merge`, `gh pr merge`
  - `DROP TABLE`, `DROP DATABASE`, `TRUNCATE TABLE`
  - Production Azure deployments (`az deployment ... prod`, `az webapp deploy ... prod`, `az containerapp up ... prod`)
  - File/directory deletions (`Remove-Item`, `Remove-Item -Recurse`, `ri`, `del`, `erase`, `rmdir`, `rmdir /s`, `rd`, `rd /s`, `rm`, `rm -r`, `rm -rf`, including chained commands)
  - Allows harmless read-only and test commands (`Get-ChildItem`, `Get-Content`, `dotnet test`, `git status`, `Select-String`).
- **`opsflow-quality-check` (`PostToolUse` on `edit_file|write_file`, enabled):** Non-destructive post-edit hook placeholder.
- **`opsflow-verification-gate` (`Stop`, disabled):** Disabled (`"enabled": false`) pending meaningful verification logic.

### Running Safety-Gate Tests
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ".\.agents\plugins\opsflow-ai-devkit\scripts\test-safety-gate.ps1"
```
