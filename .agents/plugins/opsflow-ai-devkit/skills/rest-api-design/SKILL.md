---
name: rest-api-design
description: Use this skill when designing or updating ASP.NET Core REST API endpoints, request/response contracts, pagination, validation, rate limiting, or OpenAPI documentation.
---

# REST API Design

## Conventions
- **Resource-Oriented URLs**: Use plural nouns (`/api/v1/workflows`, `/api/v1/documents/{id}`) and standard HTTP verbs (`GET`, `POST`, `PUT`, `PATCH`, `DELETE`).
- **Status Codes & Errors**: Return `200`, `201` (with `Location`), `204`, `400`, `401`, `403`, `404`, `409`, `422`, `429` using RFC 9457 `ProblemDetails`.
- **Pagination & Filtering**: Use cursor or bounded page/pageSize parameters (`maxPageSize <= 100`) for list endpoints.

## Steps
1. Inspect existing API controllers/minimal endpoints and OpenAPI configuration.
2. Define dedicated Request/Response DTOs—never expose EF Core entities directly in API contracts.
3. Validate inputs at the boundary (DataAnnotations / FluentValidation) and enforce `[Authorize]` policies.
4. Add integration tests using `WebApplicationFactory` covering happy path, validation errors, and auth/RBAC denial.
