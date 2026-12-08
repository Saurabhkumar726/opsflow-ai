using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.Workflows.DTOs;
using OpsFlow.Application.Features.Workflows.Interfaces;
using OpsFlow.Domain.Entities;

namespace OpsFlow.API.Endpoints;

public static class WorkflowEndpoints
{
    public static RouteGroupBuilder MapWorkflowEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/workflows").WithTags("Workflows");

        group.MapGet("/", async (IApplicationDbContext db, CancellationToken ct) =>
        {
            var items = await db.Workflows
                .AsNoTracking()
                .OrderBy(w => w.Name)
                .Select(w => new
                {
                    w.Id,
                    w.Name,
                    w.Description,
                    w.TriggerType,
                    w.Version,
                    w.IsPublished,
                    w.IsActive,
                    w.DefinitionJson,
                    Steps = w.Steps
                        .Where(s => !s.IsDeleted)
                        .OrderBy(s => s.StepOrder)
                        .Select(s => new
                        {
                            s.Id,
                            s.StepOrder,
                            s.Name,
                            s.NodeType,
                            s.NextStepOrder,
                            Conditions = s.Conditions.Select(c => new { c.Field, c.Operator, c.Value, c.TargetStepOrder }).ToList(),
                            Actions = s.Actions.Select(a => new { a.ActionType, a.ParametersJson }).ToList()
                        })
                        .ToList()
                })
                .ToListAsync(ct);

            return Results.Ok(items);
        })
        .RequireAuthorization(Permissions.WorkflowRead);

        group.MapPost("/", async (
            CreateWorkflowRequest request,
            IValidator<CreateWorkflowRequest> validator,
            IApplicationDbContext db,
            ICurrentTenantService currentTenant,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                var msg = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage).Distinct());
                return ErrorResult(msg, "VALIDATION_ERROR", 400, http);
            }

            var orgId = currentTenant.OrganizationId!.Value;
            var wf = new Workflow
            {
                OrganizationId = orgId,
                Name = request.Name.Trim(),
                Description = request.Description?.Trim(),
                TriggerType = request.TriggerType,
                DefinitionJson = request.DefinitionJson,
                Version = 1,
                IsPublished = false,
                IsActive = true
            };

            AddStepsToWorkflow(db, wf, orgId, request.Steps);

            db.Workflows.Add(wf);
            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = orgId,
                ActorUserId = GetActorId(principal),
                Action = "WorkflowCreated",
                EntityType = nameof(Workflow),
                EntityId = wf.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/workflows/{wf.Id}", new { wf.Id, wf.Name, wf.TriggerType, wf.IsPublished });
        })
        .RequireAuthorization(Permissions.WorkflowManage);

        group.MapPut("/{id:guid}", async (
            Guid id,
            CreateWorkflowRequest request,
            IValidator<CreateWorkflowRequest> validator,
            IApplicationDbContext db,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                var msg = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage).Distinct());
                return ErrorResult(msg, "VALIDATION_ERROR", 400, http);
            }

            var wf = await db.Workflows
                .Include(w => w.Steps).ThenInclude(s => s.Conditions)
                .Include(w => w.Steps).ThenInclude(s => s.Actions)
                .FirstOrDefaultAsync(w => w.Id == id, ct);

            if (wf is null) return ErrorResult("Workflow not found.", "WORKFLOW_NOT_FOUND", 404, http);

            wf.Name = request.Name.Trim();
            wf.Description = request.Description?.Trim();
            wf.TriggerType = request.TriggerType;
            wf.DefinitionJson = request.DefinitionJson;

            var oldConditions = wf.Steps.SelectMany(s => s.Conditions).ToList();
            var oldActions = wf.Steps.SelectMany(s => s.Actions).ToList();
            var oldSteps = wf.Steps.ToList();
            if (oldConditions.Count > 0) db.WorkflowConditions.RemoveRange(oldConditions);
            if (oldActions.Count > 0) db.WorkflowActions.RemoveRange(oldActions);
            if (oldSteps.Count > 0) db.WorkflowSteps.RemoveRange(oldSteps);
            await db.SaveChangesAsync(ct);

            AddStepsToWorkflow(db, wf, wf.OrganizationId, request.Steps);

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = wf.OrganizationId,
                ActorUserId = GetActorId(principal),
                Action = "WorkflowUpdated",
                EntityType = nameof(Workflow),
                EntityId = wf.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { wf.Id, wf.Name, wf.TriggerType, wf.Version, wf.IsPublished, wf.DefinitionJson });
        })
        .RequireAuthorization(Permissions.WorkflowManage);

        group.MapPost("/{id:guid}/publish", async (
            Guid id,
            IApplicationDbContext db,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var wf = await db.Workflows.FirstOrDefaultAsync(w => w.Id == id, ct);
            if (wf is null) return ErrorResult("Workflow not found.", "WORKFLOW_NOT_FOUND", 404, http);

            wf.IsPublished = true;
            wf.Version++;

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = wf.OrganizationId,
                ActorUserId = GetActorId(principal),
                Action = "WorkflowPublished",
                EntityType = nameof(Workflow),
                EntityId = wf.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { wf.Id, wf.Name, wf.Version, wf.IsPublished });
        })
        .RequireAuthorization(Permissions.WorkflowManage);

        group.MapPost("/{id:guid}/execute", async (
            Guid id,
            ExecuteWorkflowRequest request,
            IApplicationDbContext db,
            IWorkflowEngine engine,
            HttpContext http,
            CancellationToken ct) =>
        {
            var wf = await db.Workflows
                .Include(w => w.Steps).ThenInclude(s => s.Conditions)
                .Include(w => w.Steps).ThenInclude(s => s.Actions)
                .FirstOrDefaultAsync(w => w.Id == id, ct);

            if (wf is null) return ErrorResult("Workflow not found.", "WORKFLOW_NOT_FOUND", 404, http);

            var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == request.TicketId, ct);
            if (ticket is null) return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", 404, http);

            var exec = await engine.ExecuteWorkflowAsync(wf, ticket, ct);
            await db.SaveChangesAsync(ct);

            return Results.Ok(new { exec.Id, exec.Status, exec.StartedAtUtc, exec.CompletedAtUtc });
        })
        .RequireAuthorization(Permissions.WorkflowManage);

        group.MapGet("/executions", async (IApplicationDbContext db, CancellationToken ct) =>
        {
            var execs = await db.WorkflowExecutions
                .AsNoTracking()
                .OrderByDescending(e => e.StartedAtUtc)
                .Take(50)
                .Select(e => new
                {
                    e.Id,
                    e.WorkflowId,
                    WorkflowName = e.Workflow.Name,
                    e.TicketId,
                    e.TriggerType,
                    e.Status,
                    e.StartedAtUtc,
                    e.CompletedAtUtc,
                    Logs = e.Logs
                        .OrderBy(l => l.ExecutedAtUtc)
                        .Select(l => new { l.StepName, l.NodeType, l.Outcome, l.Details })
                        .ToList()
                })
                .ToListAsync(ct);

            return Results.Ok(execs);
        })
        .RequireAuthorization(Permissions.WorkflowRead);

        return apiV1;
    }

    private static void AddStepsToWorkflow(
        IApplicationDbContext db,
        Workflow wf,
        Guid orgId,
        IReadOnlyList<WorkflowStepDto> steps)
    {
        foreach (var sDto in steps.OrderBy(s => s.StepOrder))
        {
            var step = new WorkflowStep
            {
                OrganizationId = orgId,
                WorkflowId = wf.Id,
                StepOrder = sDto.StepOrder,
                Name = sDto.Name.Trim(),
                NodeType = sDto.NodeType,
                ConfigJson = sDto.ConfigJson,
                NextStepOrder = sDto.NextStepOrder
            };

            if (sDto.Conditions is not null)
            {
                foreach (var c in sDto.Conditions)
                {
                    step.Conditions.Add(new WorkflowCondition
                    {
                        OrganizationId = orgId,
                        WorkflowStepId = step.Id,
                        Field = c.Field,
                        Operator = c.Operator,
                        Value = c.Value,
                        TargetStepOrder = c.TargetStepOrder
                    });
                }
            }

            if (sDto.Actions is not null)
            {
                foreach (var a in sDto.Actions)
                {
                    step.Actions.Add(new WorkflowAction
                    {
                        OrganizationId = orgId,
                        WorkflowStepId = step.Id,
                        ActionType = a.ActionType,
                        ParametersJson = string.IsNullOrWhiteSpace(a.ParametersJson) ? "{}" : a.ParametersJson
                    });
                }
            }

            db.WorkflowSteps.Add(step);
        }
    }

    private static Guid? GetActorId(ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    private static string GetTraceId(HttpContext http) =>
        Activity.Current?.Id ?? http.TraceIdentifier;

    private static IResult ErrorResult(string message, string code, int statusCode, HttpContext http) =>
        Results.Json(new ApiErrorResponse(false, message, code, GetTraceId(http)), statusCode: statusCode);
}
