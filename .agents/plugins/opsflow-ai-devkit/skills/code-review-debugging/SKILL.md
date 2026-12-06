---
name: code-review-debugging
description: Use this skill when performing structured code reviews, investigating bugs, diagnosing runtime/build errors, or auditing SOLID/Clean Architecture compliance.
---

# Code Review & Debugging

## Code Review Workflow
1. Inspect the full diff and affected files—never review isolated snippets out of context.
2. Verify:
   - Correctness, edge cases, nullability, and async/cancellation handling.
   - Clean Architecture dependency direction and SOLID principles.
   - Security (auth checks, input validation, parameterized queries, no exposed secrets).
   - Performance (N+1 EF Core queries, unbounded allocations, unnecessary React re-renders).
   - Test coverage for new or modified behavior.
3. Report findings grouped by **Must Fix**, **Should Fix**, and **Suggestions** with exact file paths and line numbers.

## Debugging Workflow
1. Reproduce the issue with a minimal failing test or command output.
2. Check logs, stack traces, and configuration bindings before editing.
3. Apply the minimal root-cause fix and re-run the full relevant test suite to confirm.
