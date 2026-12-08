using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.Approvals.DTOs;
using OpsFlow.Application.Features.Notifications.Interfaces;
using OpsFlow.Application.Features.Workflows.Interfaces;
using OpsFlow.Domain.Entities;

namespace OpsFlow.API.Endpoints;

public static class ApprovalEndpoints
{
    public static RouteGroupBuilder MapApprovalEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/approvals").WithTags("Approvals");

        group.MapGet("/", async (string? status, IApplicationDbContext db, CancellationToken ct) =>
        {
            var query = db.ApprovalRequests.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(a => a.Status == status);
            }

            var items = await query
                .OrderByDescending(a => a.CreatedAt)
                .Take(100)
                .Select(a => new
                {
                    a.Id,
                    a.TicketId,
                    TicketNumber = a.Ticket.TicketNumber,
                    TicketTitle = a.Ticket.Title,
                    a.WorkflowExecutionId,
                    a.Title,
                    a.Description,
                    a.ApprovalType,
                    a.Status,
                    a.RequiredApprovals,
                    a.CreatedAt,
                    a.CompletedAtUtc,
                    Decisions = a.Decisions
                        .OrderBy(d => d.StepOrder)
                        .Select(d => new
                        {
                            d.Id,
                            d.ApproverUserId,
                            d.StepOrder,
                            d.Decision,
                            d.Comment,
                            d.DecidedAtUtc
                        })
                        .ToList()
                })
                .ToListAsync(ct);

            return Results.Ok(items);
        })
        .RequireAuthorization(Permissions.WorkflowRead);

        group.MapPost("/", async (
            CreateApprovalRequest request,
            IValidator<CreateApprovalRequest> validator,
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

            var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == request.TicketId, ct);
            if (ticket is null) return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", 404, http);

            var orgId = currentTenant.OrganizationId!.Value;
            var actorId = GetActorId(principal);

            var approval = new ApprovalRequest
            {
                OrganizationId = orgId,
                TicketId = ticket.Id,
                Title = request.Title.Trim(),
                Description = request.Description?.Trim(),
                ApprovalType = request.ApprovalType,
                Status = "Pending",
                RequiredApprovals = request.RequiredApprovals,
                RequestedByUserId = actorId
            };

            if (request.ApproverUserIds is { Count: > 0 })
            {
                var step = 1;
                foreach (var approverId in request.ApproverUserIds.Distinct())
                {
                    approval.Decisions.Add(new ApprovalDecision
                    {
                        OrganizationId = orgId,
                        ApprovalRequestId = approval.Id,
                        ApproverUserId = approverId,
                        StepOrder = step++,
                        Decision = "Pending"
                    });
                }
            }

            db.ApprovalRequests.Add(approval);
            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = orgId,
                ActorUserId = actorId,
                Action = "ApprovalRequested",
                EntityType = nameof(ApprovalRequest),
                EntityId = approval.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/approvals/{approval.Id}", new
            {
                approval.Id,
                approval.TicketId,
                approval.Title,
                approval.ApprovalType,
                approval.Status
            });
        })
        .RequireAuthorization(Permissions.WorkflowManage);

        group.MapPost("/{id:guid}/decide", async (
            Guid id,
            DecideApprovalRequest request,
            IValidator<DecideApprovalRequest> validator,
            IApplicationDbContext db,
            IWorkflowEngine workflowEngine,
            INotificationService notifications,
            IDateTimeProvider clock,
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

            var approval = await db.ApprovalRequests
                .Include(a => a.Decisions)
                .Include(a => a.Ticket)
                .Include(a => a.WorkflowExecution)
                .FirstOrDefaultAsync(a => a.Id == id, ct);

            if (approval is null) return ErrorResult("Approval request not found.", "APPROVAL_NOT_FOUND", 404, http);
            if (approval.Status != "Pending")
            {
                return ErrorResult("Approval request has already been completed.", "APPROVAL_ALREADY_COMPLETED", 400, http);
            }

            var actorId = GetActorId(principal);
            var now = clock.UtcNow;

            var targetDecision = approval.Decisions
                .OrderBy(d => d.StepOrder)
                .FirstOrDefault(d => d.ApproverUserId == actorId && d.Decision == "Pending")
                ?? approval.Decisions.OrderBy(d => d.StepOrder).FirstOrDefault(d => d.Decision == "Pending");

            if (targetDecision is not null)
            {
                targetDecision.ApproverUserId ??= actorId;
                targetDecision.Decision = request.Decision;
                targetDecision.Comment = request.Comment?.Trim();
                targetDecision.DecidedAtUtc = now;
            }
            else
            {
                db.ApprovalDecisions.Add(new ApprovalDecision
                {
                    OrganizationId = approval.OrganizationId,
                    ApprovalRequestId = approval.Id,
                    ApproverUserId = actorId,
                    StepOrder = approval.Decisions.Count + 1,
                    Decision = request.Decision,
                    Comment = request.Comment?.Trim(),
                    DecidedAtUtc = now
                });
            }

            if (request.Decision == "Rejected")
            {
                approval.Status = "Rejected";
                approval.CompletedAtUtc = now;
            }
            else
            {
                var approvedCount = approval.Decisions.Count(d => d.Decision == "Approved")
                    + (targetDecision is null ? 1 : 0);
                var allCompleted = approval.ApprovalType == "Sequential"
                    ? approval.Decisions.All(d => d.Decision == "Approved")
                    : approvedCount >= approval.RequiredApprovals;

                if (allCompleted)
                {
                    approval.Status = "Approved";
                    approval.CompletedAtUtc = now;
                }
            }

            db.TicketHistories.Add(new TicketHistory
            {
                OrganizationId = approval.OrganizationId,
                TicketId = approval.TicketId,
                ActorUserId = actorId,
                EventType = $"Approval{request.Decision}",
                OldValue = "Pending",
                NewValue = approval.Status,
                Notes = request.Comment?.Trim()
            });

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = approval.OrganizationId,
                ActorUserId = actorId,
                Action = "ApprovalDecided",
                EntityType = nameof(ApprovalRequest),
                EntityId = approval.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            if (approval.Status is "Approved" or "Rejected"
                && approval.WorkflowExecution is not null
                && approval.WorkflowExecution.Status == "WaitingApproval"
                && approval.WorkflowStepOrder.HasValue)
            {
                await workflowEngine.ResumeAfterApprovalAsync(
                    approval.WorkflowExecution,
                    approval.Ticket,
                    approval.WorkflowStepOrder.Value,
                    approval.Status == "Approved",
                    ct);
            }

            await db.SaveChangesAsync(ct);

            if (approval.RequestedByUserId.HasValue)
            {
                await notifications.NotifyUserAsync(
                    approval.OrganizationId,
                    approval.RequestedByUserId.Value,
                    $"Approval {approval.Status}",
                    $"{approval.Title} was {approval.Status.ToLowerInvariant()}.",
                    "ApprovalDecision",
                    nameof(ApprovalRequest),
                    approval.Id.ToString(),
                    ct);
            }

            return Results.Ok(new
            {
                approval.Id,
                approval.Status,
                approval.CompletedAtUtc,
                WorkflowStatus = approval.WorkflowExecution?.Status
            });
        })
        .RequireAuthorization(Permissions.WorkflowManage);

        return apiV1;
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
