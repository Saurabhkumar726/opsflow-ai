---
name: secure-auth-rbac
description: Use this skill when implementing or auditing authentication, JWT/OIDC, role-based access control (RBAC), SignalR hub authorization, or secrets management in OpsFlow AI.
---

# Secure Authentication & RBAC

## Implementation Guidelines
1. **Authentication**:
   - Use ASP.NET Core JWT Bearer or OIDC with strict `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, and short token lifetimes.
   - Secure SignalR hubs with `[Authorize]` and pass tokens safely over WebSocket query string only on HTTPS with explicit `OnMessageReceived` path scoping.
2. **Authorization & RBAC**:
   - Enforce `[Authorize(Policy = "...")]` on endpoints and default-deny (`FallbackPolicy`) where appropriate.
   - Always verify resource/tenant ownership in the Application/Infrastructure layer (prevent IDOR).
3. **Secrets & Transport**:
   - Store secrets in `dotnet user-secrets` (local dev), environment variables, or Azure Key Vault (cloud)—never in `appsettings.json` or source code.
   - Restrict CORS to explicit allowed origins; never combine `AllowAnyOrigin()` with `AllowCredentials()`.
