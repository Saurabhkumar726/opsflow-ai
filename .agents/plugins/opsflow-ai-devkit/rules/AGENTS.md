# OpsFlow AI Engineering & Safety Rules

These rules apply whenever the **OpsFlow AI Development Toolkit** plugin is active in the workspace.

## Workspace & Codebase Integrity

1. **Inspect before editing:** Always read and inspect existing files, project structure, and surrounding conventions before making changes.
2. **Preserve existing functionality:** Do not break or silently alter existing application behavior, APIs, or configurations unless explicitly requested.
3. **Never delete files without approval:** Do not delete source files, configuration files, or data assets without explicit user confirmation.

## Architecture & Code Quality

4. **Follow SOLID and Clean Architecture:** Keep domain, application, infrastructure, and presentation/API concerns separated with clear dependency boundaries.
5. **Write maintainable and reusable components:** Avoid duplicated logic, keep functions and components focused, and reuse existing helpers and patterns.
6. **Maintain responsive light and dark themes:** All frontend UI components built with React, TypeScript, and Tailwind CSS must support responsive layouts and both light and dark themes cleanly.
7. **Add appropriate tests for new functionality:** Include unit, integration, or Playwright end-to-end tests alongside new features and bug fixes, and verify they pass.

## Security & Secrets Hygiene

8. **Use secure coding practices:** Validate all inputs, parameterize SQL queries, enforce least-privilege RBAC and authentication checks, and follow OWASP best practices.
9. **Never expose environment variables or secrets:** Never hardcode, log, print, or commit API keys, connection strings, passwords, JWT secrets, or `.env` values.

## Approval Gates (Non-Negotiable)

10. **Never push or merge GitHub changes without approval:** Do not run `git push`, merge pull requests, or modify remote branches without explicit user approval.
11. **Never deploy to production without approval:** Do not trigger production deployments, Azure production resource mutations, or release pipelines without explicit user approval.
12. **Never execute destructive database operations without approval:** Do not run `DROP`, `TRUNCATE`, unapproved schema migrations, or bulk `DELETE` operations without explicit user approval.
