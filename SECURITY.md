# Security Policy

## Reporting a Vulnerability
Please do not open public GitHub issues for security vulnerabilities. Report security issues privately to the repository maintainer.

## Security Baseline
- Never commit secrets, API keys, JWT signing keys, or database credentials.
- Use `dotnet user-secrets`, environment variables, or Azure Key Vault for sensitive configuration.
- Enforce authentication, RBAC/permission checks, and tenant isolation (`OrganizationId`) across all API endpoints, SignalR hubs, background jobs, and AI tool executions.
- Use parameterized EF Core queries and validate all inputs with FluentValidation.
