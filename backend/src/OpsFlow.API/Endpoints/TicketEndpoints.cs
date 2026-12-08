using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.Notifications.Interfaces;
using OpsFlow.Application.Features.Sla.Interfaces;
using OpsFlow.Application.Features.Tickets.DTOs;
using OpsFlow.Application.Features.Workflows.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Domain.Rules;

namespace OpsFlow.API.Endpoints;

public static class TicketEndpoints
{
    public static RouteGroupBuilder MapTicketEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/tickets").WithTags("Tickets");

        group.MapGet("/", async (
            IApplicationDbContext db,
            ClaimsPrincipal principal,
            string? status,
            string? priority,
            string? type,
            string? search,
            bool? assignedToMe,
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = db.Tickets.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(t => t.Status == status);
            if (!string.IsNullOrWhiteSpace(priority)) query = query.Where(t => t.Priority == priority);
            if (!string.IsNullOrWhiteSpace(type)) query = query.Where(t => t.Type == type);
            if (assignedToMe == true && GetActorId(principal) is Guid actorId)
            {
                query = query.Where(t => t.AssignedAgentId == actorId);
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(t => t.Title.Contains(term) || t.TicketNumber.Contains(term));
            }

            var totalCount = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(t => t.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new
                {
                    t.Id,
                    t.OrganizationId,
                    t.TicketNumber,
                    t.Title,
                    t.Type,
                    t.Category,
                    t.Priority,
                    t.Status,
                    t.RequesterId,
                    RequesterName = t.Requester.FullName,
                    t.AssignedAgentId,
                    AssignedAgentName = t.AssignedAgent != null ? t.AssignedAgent.FullName : null,
                    t.TeamId,
                    TeamName = t.Team != null ? t.Team.Name : null,
                    t.CreatedAt,
                    t.DueAtUtc
                })
                .ToListAsync(ct);

            return Results.Ok(new { page, pageSize, totalCount, items });
        })
        .RequireAuthorization(Permissions.TicketRead);

        group.MapGet("/{id:guid}", async (
            Guid id,
            IApplicationDbContext db,
            HttpContext http,
            CancellationToken ct) =>
        {
            var ticket = await db.Tickets
                .AsNoTracking()
                .Where(t => t.Id == id)
                .Select(t => new
                {
                    t.Id,
                    t.OrganizationId,
                    t.TicketNumber,
                    t.Title,
                    t.Description,
                    t.Type,
                    t.Category,
                    t.Subcategory,
                    t.Priority,
                    t.Status,
                    t.RequesterId,
                    RequesterName = t.Requester.FullName,
                    t.AssignedAgentId,
                    AssignedAgentName = t.AssignedAgent != null ? t.AssignedAgent.FullName : null,
                    t.DepartmentId,
                    t.TeamId,
                    t.ServiceItemId,
                    t.FormDataJson,
                    t.CreatedAt,
                    t.UpdatedAt,
                    t.DueAtUtc,
                    t.ResolvedAtUtc,
                    t.ClosedAtUtc,
                    Incident = t.IncidentDetails == null ? null : new
                    {
                        t.IncidentDetails.Impact,
                        t.IncidentDetails.Urgency,
                        t.IncidentDetails.AffectedService,
                        t.IncidentDetails.RootCause,
                        t.IncidentDetails.ResolutionSummary,
                        t.IncidentDetails.DetectedAtUtc,
                        t.IncidentDetails.MitigatedAtUtc
                    },
                    ServiceRequest = t.ServiceRequestDetails == null ? null : new
                    {
                        t.ServiceRequestDetails.ServiceItemId,
                        t.ServiceRequestDetails.ApprovalStatus,
                        t.ServiceRequestDetails.FulfillmentNotes,
                        t.ServiceRequestDetails.CompletedAtUtc
                    }
                })
                .FirstOrDefaultAsync(ct);

            return ticket is null
                ? ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", StatusCodes.Status404NotFound, http)
                : Results.Ok(ticket);
        })
        .RequireAuthorization(Permissions.TicketRead);

        group.MapPost("/", async (
            CreateTicketRequest request,
            IValidator<CreateTicketRequest> validator,
            IApplicationDbContext db,
            ISlaService slaService,
            IWorkflowEngine workflowEngine,
            INotificationService notifications,
            ICurrentTenantService currentTenant,
            IDateTimeProvider clock,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid) return ValidationError(validation, http);

            var actorId = GetActorId(principal);
            if (!actorId.HasValue || !currentTenant.OrganizationId.HasValue) return Results.Unauthorized();

            var orgId = currentTenant.OrganizationId.Value;

            ServiceItem? serviceItem = null;
            if (request.ServiceItemId.HasValue)
            {
                serviceItem = await db.ServiceItems.FirstOrDefaultAsync(i => i.Id == request.ServiceItemId.Value, ct);
                if (serviceItem is null)
                {
                    return ErrorResult("Service item not found.", "SERVICE_ITEM_NOT_FOUND", StatusCodes.Status404NotFound, http);
                }
            }

            var priority = request.Priority ?? serviceItem?.DefaultPriority ?? "Medium";
            if (request.Type == "Incident" && request.Impact is not null && request.Urgency is not null)
            {
                priority = TicketLifecycle.CalculatePriority(request.Impact, request.Urgency);
            }

            var count = await db.Tickets.IgnoreQueryFilters()
                .CountAsync(t => t.OrganizationId == orgId, ct);
            var ticketNumber = $"OPS-{(count + 1):D5}";

            var ticket = new Ticket
            {
                OrganizationId = orgId,
                TicketNumber = ticketNumber,
                Title = request.Title.Trim(),
                Description = request.Description.Trim(),
                Type = request.Type,
                Category = request.Category.Trim(),
                Subcategory = request.Subcategory?.Trim(),
                Priority = priority,
                Status = "New",
                RequesterId = actorId.Value,
                DepartmentId = request.DepartmentId,
                TeamId = request.TeamId ?? serviceItem?.OwnerTeamId,
                ServiceItemId = request.ServiceItemId,
                FormDataJson = request.FormDataJson
            };

            db.Tickets.Add(ticket);
            await slaService.AttachSlaAsync(ticket, ct);
            await workflowEngine.ExecuteForTicketAsync(ticket, "TicketCreated", ct);

            db.TicketHistories.Add(new TicketHistory
            {
                OrganizationId = orgId,
                TicketId = ticket.Id,
                ActorUserId = actorId,
                EventType = "Created",
                NewValue = ticket.Status,
                Notes = $"{ticket.Type} {ticketNumber} created with priority {priority}"
            });

            if (request.Type == "Incident")
            {
                db.Incidents.Add(new Incident
                {
                    OrganizationId = orgId,
                    TicketId = ticket.Id,
                    Impact = request.Impact ?? "Medium",
                    Urgency = request.Urgency ?? "Medium",
                    AffectedService = request.AffectedService?.Trim(),
                    DetectedAtUtc = clock.UtcNow
                });
            }
            else if (request.Type == "ServiceRequest")
            {
                db.ServiceRequests.Add(new ServiceRequest
                {
                    OrganizationId = orgId,
                    TicketId = ticket.Id,
                    ServiceItemId = request.ServiceItemId,
                    ApprovalStatus = serviceItem?.RequiresApproval == true ? "Pending" : "NotRequired"
                });
            }

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = orgId,
                ActorUserId = actorId,
                Action = "TicketCreated",
                EntityType = nameof(Ticket),
                EntityId = ticket.Id.ToString(),
                DetailsJson = $"{{\"ticketNumber\":\"{ticketNumber}\",\"type\":\"{ticket.Type}\"}}",
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);

            await notifications.NotifyUserAsync(
                orgId,
                actorId.Value,
                $"Ticket {ticketNumber} created",
                $"Your {ticket.Type} '{ticket.Title}' is now {ticket.Status}.",
                "TicketCreated",
                nameof(Ticket),
                ticket.Id.ToString(),
                ct);

            return Results.Created($"/api/v1/tickets/{ticket.Id}", new
            {
                ticket.Id,
                ticket.TicketNumber,
                ticket.Title,
                ticket.Type,
                ticket.Priority,
                ticket.Status
            });
        })
        .RequireAuthorization(Permissions.TicketCreate);

        group.MapPatch("/{id:guid}/assign", async (
            Guid id,
            AssignTicketRequest request,
            IApplicationDbContext db,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct);
            if (ticket is null) return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", StatusCodes.Status404NotFound, http);

            if (request.AssignedAgentId.HasValue && !await db.Users.AnyAsync(u => u.Id == request.AssignedAgentId.Value, ct))
            {
                return ErrorResult("Assigned agent not found.", "USER_NOT_FOUND", StatusCodes.Status404NotFound, http);
            }

            if (request.TeamId.HasValue && !await db.Teams.AnyAsync(t => t.Id == request.TeamId.Value, ct))
            {
                return ErrorResult("Team not found.", "TEAM_NOT_FOUND", StatusCodes.Status404NotFound, http);
            }

            ticket.AssignedAgentId = request.AssignedAgentId ?? ticket.AssignedAgentId;
            ticket.TeamId = request.TeamId ?? ticket.TeamId;
            var oldStatus = ticket.Status;
            if (ticket.Status is "New" or "Triaged")
            {
                ticket.Status = "Assigned";
            }

            db.TicketHistories.Add(new TicketHistory
            {
                OrganizationId = ticket.OrganizationId,
                TicketId = ticket.Id,
                ActorUserId = GetActorId(principal),
                EventType = "Assigned",
                OldValue = oldStatus,
                NewValue = ticket.Status,
                Notes = $"Assigned agent={ticket.AssignedAgentId}, team={ticket.TeamId}"
            });

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = ticket.OrganizationId,
                ActorUserId = GetActorId(principal),
                Action = "TicketAssigned",
                EntityType = nameof(Ticket),
                EntityId = ticket.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { ticket.Id, ticket.TicketNumber, ticket.Status, ticket.AssignedAgentId, ticket.TeamId });
        })
        .RequireAuthorization(Permissions.TicketAssign);

        group.MapPatch("/{id:guid}/status", async (
            Guid id,
            UpdateTicketStatusRequest request,
            IValidator<UpdateTicketStatusRequest> validator,
            IApplicationDbContext db,
            ISlaService slaService,
            IDateTimeProvider clock,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid) return ValidationError(validation, http);

            if (request.Status is "Resolved" or "Closed" &&
                !principal.IsInRole("Super Admin") &&
                !principal.HasClaim("permission", Permissions.TicketResolve))
            {
                return ErrorResult("Ticket.Resolve permission is required to resolve or close tickets.", "FORBIDDEN", StatusCodes.Status403Forbidden, http);
            }

            var ticket = await db.Tickets
                .Include(t => t.IncidentDetails)
                .Include(t => t.ServiceRequestDetails)
                .FirstOrDefaultAsync(t => t.Id == id, ct);

            if (ticket is null) return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", StatusCodes.Status404NotFound, http);

            if (!TicketLifecycle.CanTransition(ticket.Status, request.Status))
            {
                return ErrorResult(
                    $"Invalid transition from '{ticket.Status}' to '{request.Status}'.",
                    "INVALID_STATUS_TRANSITION",
                    StatusCodes.Status400BadRequest,
                    http);
            }

            var previousStatus = ticket.Status;
            ticket.Status = request.Status;
            var now = clock.UtcNow;

            await slaService.HandleStatusChangeAsync(ticket, previousStatus, ticket.Status, ct);

            db.TicketHistories.Add(new TicketHistory
            {
                OrganizationId = ticket.OrganizationId,
                TicketId = ticket.Id,
                ActorUserId = GetActorId(principal),
                EventType = "StatusChanged",
                OldValue = previousStatus,
                NewValue = ticket.Status,
                Notes = request.ResolutionSummary
            });

            if (request.Status == "Resolved")
            {
                ticket.ResolvedAtUtc = now;
                if (ticket.IncidentDetails is not null)
                {
                    ticket.IncidentDetails.ResolutionSummary = request.ResolutionSummary ?? ticket.IncidentDetails.ResolutionSummary;
                    ticket.IncidentDetails.MitigatedAtUtc ??= now;
                }
                if (ticket.ServiceRequestDetails is not null)
                {
                    ticket.ServiceRequestDetails.FulfillmentNotes = request.ResolutionSummary ?? ticket.ServiceRequestDetails.FulfillmentNotes;
                    ticket.ServiceRequestDetails.CompletedAtUtc ??= now;
                }
            }
            else if (request.Status == "Closed")
            {
                ticket.ClosedAtUtc = now;
            }

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = ticket.OrganizationId,
                ActorUserId = GetActorId(principal),
                Action = "TicketStatusChanged",
                EntityType = nameof(Ticket),
                EntityId = ticket.Id.ToString(),
                DetailsJson = $"{{\"status\":\"{ticket.Status}\"}}",
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { ticket.Id, ticket.TicketNumber, ticket.Status, ticket.ResolvedAtUtc, ticket.ClosedAtUtc });
        })
        .RequireAuthorization(Permissions.TicketUpdate);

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

    private static IResult ValidationError(FluentValidation.Results.ValidationResult validation, HttpContext http)
    {
        var msg = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage).Distinct());
        return ErrorResult(msg, "VALIDATION_ERROR", StatusCodes.Status400BadRequest, http);
    }
}
