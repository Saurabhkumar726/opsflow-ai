using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Security;

namespace OpsFlow.API.Endpoints;

public static class AuditEndpoints
{
    public static RouteGroupBuilder MapAuditEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/audit-logs").WithTags("Audit & Security").RequireAuthorization(Permissions.AuditLogRead);

        group.MapGet("/", async (
            string? action,
            string? entityType,
            int page,
            int pageSize,
            IApplicationDbContext db,
            CancellationToken ct) =>
        {
            var safePage = Math.Max(1, page == 0 ? 1 : page);
            var safeSize = Math.Clamp(pageSize == 0 ? 25 : pageSize, 1, 100);

            var query = db.AuditLogs.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(action))
            {
                query = query.Where(a => a.Action == action.Trim());
            }

            if (!string.IsNullOrWhiteSpace(entityType))
            {
                query = query.Where(a => a.EntityType == entityType.Trim());
            }

            var totalCount = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(a => a.CreatedAt)
                .Skip((safePage - 1) * safeSize)
                .Take(safeSize)
                .Select(a => new
                {
                    a.Id,
                    a.ActorUserId,
                    a.Action,
                    a.EntityType,
                    a.EntityId,
                    a.TraceId,
                    a.CreatedAt
                })
                .ToListAsync(ct);

            return Results.Ok(new { totalCount, page = safePage, pageSize = safeSize, items });
        });

        group.MapGet("/security-summary", async (IApplicationDbContext db, CancellationToken ct) =>
        {
            var totalAuditEvents = await db.AuditLogs.AsNoTracking().CountAsync(ct);
            var failedLogins = await db.AuditLogs.AsNoTracking().CountAsync(a => a.Action == "LoginFailed", ct);
            var aiBlockedCount = await db.AiExecutionLogs.AsNoTracking().CountAsync(l => l.GuardrailStatus == "Blocked", ct);
            var activeUsersCount = await db.Users.AsNoTracking().CountAsync(u => u.IsActive, ct);

            return Results.Ok(new
            {
                totalAuditEvents,
                failedLogins,
                aiBlockedCount,
                activeUsersCount,
                securityHeadersEnabled = true,
                rateLimitingEnabled = true
            });
        });

        return apiV1;
    }
}
