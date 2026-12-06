---
name: postgresql-optimization
description: Use this skill when analyzing slow SQL/EF Core queries, designing PostgreSQL indexes, tuning connection pooling, or planning safe database migrations.
---

# PostgreSQL Optimization

## Inspection & Query Tuning
1. Use read-only inspection (`EXPLAIN (ANALYZE, BUFFERS)`) to identify sequential scans, sort spills, and excessive buffer reads.
2. Eliminate N+1 queries in EF Core using `.AsNoTracking()` for read-only queries, explicit projections (`.Select(...)`), or `.AsSplitQuery()` where appropriate.
3. Choose the right index type:
   - **B-tree**: equality, range, and sorting (`WHERE tenant_id = $1 AND created_at > $2`).
   - **GIN**: `jsonb` containment (`@>`) and full-text search (`tsvector`).
   - **Partial indexes**: filtered subsets (e.g., `WHERE deleted_at IS NULL`).

## Safety Rules
- Always parameterize queries; never interpolate user input into raw SQL.
- Never run `DROP`, `TRUNCATE`, or bulk `DELETE` without explicit user approval.
- Pair hot read paths with Redis cache-aside and explicit invalidation keys.
