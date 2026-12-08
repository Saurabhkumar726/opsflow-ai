using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.Sla.Interfaces;
using OpsFlow.Domain.Entities;

namespace OpsFlow.API.Endpoints;

public sealed record CreateSlaPolicyRequest(
    string Name,
    string Priority,
    int ResponseTargetMinutes,
    int ResolutionTargetMinutes,
    bool BusinessHoursOnly);

public static class SlaEndpoints
{
    public static RouteGroupBuilder MapSlaEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/sla").WithTags("SLA");

        group.MapGet("/policies", async (
            IApplicationDbContext db,
            ICacheService cache,
            ICurrentTenantService currentTenant,
            CancellationToken ct) =>
        {
            var scope = $"sla:{currentTenant.OrganizationId}";
            var policies = await cache.GetOrCreateAsync(scope, "policies", async innerCt =>
                await db.SLAPolicies
                    .AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.ResolutionTargetMinutes)
                    .Select(p => new
                    {
                        p.Id,
                        p.Name,
                        p.Priority,
                        p.ResponseTargetMinutes,
                        p.ResolutionTargetMinutes,
                        p.BusinessHoursOnly,
                        EscalationRules = p.EscalationRules
                            .OrderBy(r => r.ThresholdPercent)
                            .Select(r => new { r.ThresholdPercent, r.ActionType, r.NotifyRoleName })
                            .ToList()
                    })
                    .ToListAsync(innerCt),
                TimeSpan.FromMinutes(5),
                ct);

            return Results.Ok(policies);
        })
        .RequireAuthorization(Permissions.TicketRead);

        group.MapPost("/policies", async (
            CreateSlaPolicyRequest request,
            IApplicationDbContext db,
            ICacheService cache,
            ICurrentTenantService currentTenant,
            HttpContext http,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name) || request.ResolutionTargetMinutes <= 0)
            {
                var traceId = Activity.Current?.Id ?? http.TraceIdentifier;
                return Results.Json(new ApiErrorResponse(false, "Invalid SLA policy parameters.", "VALIDATION_ERROR", traceId), statusCode: 400);
            }

            var orgId = currentTenant.OrganizationId!.Value;
            var policy = new SLAPolicy
            {
                OrganizationId = orgId,
                Name = request.Name.Trim(),
                Priority = request.Priority,
                ResponseTargetMinutes = request.ResponseTargetMinutes,
                ResolutionTargetMinutes = request.ResolutionTargetMinutes,
                BusinessHoursOnly = request.BusinessHoursOnly,
                IsActive = true
            };

            db.SLAPolicies.Add(policy);
            await db.SaveChangesAsync(ct);
            await cache.InvalidateScopeAsync($"sla:{orgId}", ct);

            return Results.Created($"/api/v1/sla/policies/{policy.Id}", new
            {
                policy.Id,
                policy.Name,
                policy.Priority,
                policy.ResponseTargetMinutes,
                policy.ResolutionTargetMinutes
            });
        })
        .RequireAuthorization(Permissions.UserUpdate);

        group.MapGet("/tickets/{ticketId:guid}", async (
            Guid ticketId,
            IApplicationDbContext db,
            HttpContext http,
            CancellationToken ct) =>
        {
            var sla = await db.TicketSLAs
                .AsNoTracking()
                .Where(s => s.TicketId == ticketId)
                .Select(s => new
                {
                    s.Id,
                    s.TicketId,
                    PolicyName = s.SLAPolicy.Name,
                    s.StartedAtUtc,
                    s.ResponseDueAtUtc,
                    s.ResolutionDueAtUtc,
                    s.PausedAtUtc,
                    s.TotalPausedMinutes,
                    s.LastThresholdReached,
                    s.IsBreached,
                    s.BreachedAtUtc,
                    Events = s.Events
                        .OrderByDescending(e => e.CreatedAt)
                        .Select(e => new { e.EventType, e.ThresholdPercent, e.Notes, e.CreatedAt })
                        .ToList()
                })
                .FirstOrDefaultAsync(ct);

            if (sla is null)
            {
                var traceId = Activity.Current?.Id ?? http.TraceIdentifier;
                return Results.Json(new ApiErrorResponse(false, "Ticket SLA not found.", "SLA_NOT_FOUND", traceId), statusCode: 404);
            }

            return Results.Ok(sla);
        })
        .RequireAuthorization(Permissions.TicketRead);

        group.MapPost("/evaluate", async (ISlaService slaService, CancellationToken ct) =>
        {
            var summary = await slaService.EvaluateActiveSlasAsync(ct);
            return Results.Ok(summary);
        })
        .RequireAuthorization(Permissions.TicketUpdate);

        return apiV1;
    }
}
