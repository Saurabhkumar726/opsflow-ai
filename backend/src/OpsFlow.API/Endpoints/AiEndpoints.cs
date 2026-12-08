using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.AI.DTOs;
using OpsFlow.Application.Features.AI.Interfaces;
using OpsFlow.Domain.Entities;

namespace OpsFlow.API.Endpoints;

public static class AiEndpoints
{
    public static RouteGroupBuilder MapAiEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/ai").WithTags("AI Intelligence").RequireAuthorization(Permissions.AiUse);

        group.MapPost("/tickets/{id:guid}/triage", async (
            Guid id,
            IApplicationDbContext db,
            ITicketIntelligenceService ai,
            IAiGuardrailService guardrails,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var ticket = await db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
            if (ticket is null) return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", 404, http);

            var sw = Stopwatch.StartNew();
            var check = guardrails.InspectAndSanitize($"{ticket.Title}\n{ticket.Description}");
            if (check.IsBlocked)
            {
                await RecordAiAuditAsync(db, ticket.OrganizationId, principal, "Triage", "Guardrail", (int)sw.ElapsedMilliseconds, check, "Blocked", ct);
                return ErrorResult(check.Reason ?? "Request blocked by AI guardrails.", "AI_GUARDRAIL_BLOCKED", 400, http);
            }

            var result = await ai.TriageTicketAsync(ticket, ct);
            await RecordAiAuditAsync(db, ticket.OrganizationId, principal, "Triage", result.Provider, (int)sw.ElapsedMilliseconds, check, "Succeeded", ct);
            return Results.Ok(result);
        });

        group.MapPost("/tickets/{id:guid}/summarize", async (
            Guid id,
            IApplicationDbContext db,
            ITicketIntelligenceService ai,
            HttpContext http,
            CancellationToken ct) =>
        {
            var ticket = await db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
            if (ticket is null) return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", 404, http);

            var comments = await db.TicketComments
                .AsNoTracking()
                .Where(c => c.TicketId == id)
                .OrderBy(c => c.CreatedAt)
                .ToListAsync(ct);

            var result = await ai.SummarizeTicketAsync(ticket, comments, ct);
            return Results.Ok(result);
        });

        group.MapPost("/tickets/{id:guid}/suggest-reply", async (
            Guid id,
            SuggestReplyRequest? request,
            IApplicationDbContext db,
            ITicketIntelligenceService ai,
            HttpContext http,
            CancellationToken ct) =>
        {
            var ticket = await db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
            if (ticket is null) return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", 404, http);

            var comments = await db.TicketComments
                .AsNoTracking()
                .Where(c => c.TicketId == id)
                .OrderBy(c => c.CreatedAt)
                .ToListAsync(ct);

            var result = await ai.SuggestReplyAsync(ticket, comments, request?.Tone ?? "Professional", ct);
            return Results.Ok(result);
        });

        group.MapGet("/tickets/{id:guid}/similar", async (
            Guid id,
            IApplicationDbContext db,
            HttpContext http,
            CancellationToken ct) =>
        {
            var ticket = await db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
            if (ticket is null) return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", 404, http);

            var candidates = await db.Tickets
                .AsNoTracking()
                .Where(t => t.Id != id && (t.Category == ticket.Category || t.Priority == ticket.Priority))
                .OrderByDescending(t => t.CreatedAt)
                .Take(5)
                .Select(t => new SimilarTicketDto(t.Id, t.TicketNumber, t.Title, t.Category, t.Priority, t.Status))
                .ToListAsync(ct);

            return Results.Ok(candidates);
        });

        group.MapPost("/rag/reindex", async (
            IRagService rag,
            ICurrentTenantService currentTenant,
            CancellationToken ct) =>
        {
            var orgId = currentTenant.OrganizationId!.Value;
            var result = await rag.ReindexTenantAsync(orgId, ct);
            return Results.Ok(result);
        })
        .RequireAuthorization(Permissions.KnowledgeManage);

        group.MapPost("/rag/ask", async (
            RagAskRequest request,
            IRagService rag,
            IAiGuardrailService guardrails,
            IApplicationDbContext db,
            ICurrentTenantService currentTenant,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Question))
            {
                return ErrorResult("Question is required.", "VALIDATION_ERROR", 400, http);
            }

            var orgId = currentTenant.OrganizationId!.Value;
            var sw = Stopwatch.StartNew();
            var check = guardrails.InspectAndSanitize(request.Question.Trim());
            if (check.IsBlocked)
            {
                await RecordAiAuditAsync(db, orgId, principal, "RagAsk", "Guardrail", (int)sw.ElapsedMilliseconds, check, "Blocked", ct);
                return ErrorResult(check.Reason ?? "Request blocked by AI guardrails.", "AI_GUARDRAIL_BLOCKED", 400, http);
            }

            var result = await rag.AskAsync(orgId, check.SanitizedText, request.TopK, ct);
            await RecordAiAuditAsync(db, orgId, principal, "RagAsk", result.Provider, (int)sw.ElapsedMilliseconds, check, "Succeeded", ct);
            return Results.Ok(result);
        });

        group.MapGet("/agent/tools", (IAgentOrchestrator agent) =>
            Results.Ok(agent.GetAvailableTools()));

        group.MapPost("/agent/run", async (
            AgentRunRequest request,
            IAgentOrchestrator agent,
            IAiGuardrailService guardrails,
            IApplicationDbContext db,
            ICurrentTenantService currentTenant,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Goal))
            {
                return ErrorResult("Goal is required.", "VALIDATION_ERROR", 400, http);
            }

            var orgId = currentTenant.OrganizationId!.Value;
            var sw = Stopwatch.StartNew();
            var check = guardrails.InspectAndSanitize(request.Goal.Trim());
            if (check.IsBlocked)
            {
                await RecordAiAuditAsync(db, orgId, principal, "AgentRun", "Guardrail", (int)sw.ElapsedMilliseconds, check, "Blocked", ct);
                return ErrorResult(check.Reason ?? "Request blocked by AI guardrails.", "AI_GUARDRAIL_BLOCKED", 400, http);
            }

            var result = await agent.RunAsync(orgId, principal, request with { Goal = check.SanitizedText }, ct);
            await RecordAiAuditAsync(db, orgId, principal, "AgentRun", result.Provider, (int)sw.ElapsedMilliseconds, check, "Succeeded", ct);
            return Results.Ok(result);
        });

        group.MapGet("/audit", async (IApplicationDbContext db, CancellationToken ct) =>
        {
            var logs = await db.AiExecutionLogs
                .AsNoTracking()
                .OrderByDescending(l => l.CreatedAt)
                .Take(100)
                .Select(l => new
                {
                    l.Id,
                    l.UserId,
                    l.Feature,
                    l.Provider,
                    l.PromptTokens,
                    l.CompletionTokens,
                    l.LatencyMs,
                    l.GuardrailStatus,
                    l.GuardrailReason,
                    l.Outcome,
                    l.CreatedAt
                })
                .ToListAsync(ct);

            return Results.Ok(logs);
        })
        .RequireAuthorization(Permissions.AuditLogRead);

        return apiV1;
    }

    private static async Task RecordAiAuditAsync(
        IApplicationDbContext db,
        Guid organizationId,
        ClaimsPrincipal principal,
        string feature,
        string provider,
        int latencyMs,
        GuardrailCheckResult check,
        string outcome,
        CancellationToken ct)
    {
        var rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        Guid.TryParse(rawId, out var userId);

        db.AiExecutionLogs.Add(new AiExecutionLog
        {
            OrganizationId = organizationId,
            UserId = userId == Guid.Empty ? null : userId,
            Feature = feature,
            Provider = provider,
            LatencyMs = Math.Max(0, latencyMs),
            GuardrailStatus = check.Status,
            GuardrailReason = check.Reason,
            Outcome = outcome
        });
        await db.SaveChangesAsync(ct);
    }

    private static IResult ErrorResult(string message, string code, int statusCode, HttpContext http) =>
        Results.Json(
            new ApiErrorResponse(false, message, code, Activity.Current?.Id ?? http.TraceIdentifier),
            statusCode: statusCode);
}
