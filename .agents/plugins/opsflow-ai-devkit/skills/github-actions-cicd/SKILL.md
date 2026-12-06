---
name: github-actions-cicd
description: Use this skill when creating or updating GitHub Actions workflows for .NET/React CI builds, automated tests, linting, security scanning, or staged CD pipelines.
---

# GitHub Actions CI/CD

## Pipeline Structure
1. **CI Workflow (on PR & push to main)**:
   - Backend: `dotnet restore`, `dotnet build --no-restore`, `dotnet test --no-build`.
   - Frontend: `npm ci`, `npm run lint`, `npx tsc --noEmit`, `npm run build`.
   - E2E: Playwright tests against built artifacts or compose services.
   - Security: Dependency audit (`dotnet list package --vulnerable`, `npm audit --audit-level=high`).
2. **Security & Hardening**:
   - Pin third-party actions to full commit SHAs or verified major tags.
   - Use minimal `permissions:` (`contents: read`) and OIDC federated credentials (`azure/login`) instead of long-lived service principal secrets.
3. **Approval Gate**: **Never push, merge PRs, or trigger production deployment workflows without explicit user approval.**
