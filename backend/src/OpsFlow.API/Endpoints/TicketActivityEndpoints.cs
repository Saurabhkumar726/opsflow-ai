using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Common.Security;
using OpsFlow.Domain.Entities;

namespace OpsFlow.API.Endpoints;

public sealed record AddCommentRequest(string Body, bool IsInternal = false);

public static class TicketActivityEndpoints
{
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".txt", ".csv", ".json", ".log", ".docx", ".xlsx"
    };

    public static RouteGroupBuilder MapTicketActivityEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/tickets/{ticketId:guid}").WithTags("TicketActivity");

        group.MapGet("/comments", async (
            Guid ticketId,
            IApplicationDbContext db,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            if (!await db.Tickets.AnyAsync(t => t.Id == ticketId, ct))
            {
                return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", StatusCodes.Status404NotFound, http);
            }

            var canSeeInternal = CanUseInternalNotes(principal);

            var comments = await db.TicketComments
                .AsNoTracking()
                .Where(c => c.TicketId == ticketId && (canSeeInternal || !c.IsInternal))
                .OrderBy(c => c.CreatedAt)
                .Select(c => new
                {
                    c.Id,
                    c.TicketId,
                    c.AuthorUserId,
                    AuthorName = c.Author.FullName,
                    c.Body,
                    c.IsInternal,
                    c.CreatedAt
                })
                .ToListAsync(ct);

            return Results.Ok(comments);
        })
        .RequireAuthorization(Permissions.TicketRead);

        group.MapPost("/comments", async (
            Guid ticketId,
            AddCommentRequest request,
            IApplicationDbContext db,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Body) || request.Body.Length > 4000)
            {
                return ErrorResult("Comment body is required and must be <= 4000 characters.", "VALIDATION_ERROR", StatusCodes.Status400BadRequest, http);
            }

            if (request.IsInternal && !CanUseInternalNotes(principal))
            {
                return ErrorResult("Ticket.Update permission is required for internal notes.", "FORBIDDEN", StatusCodes.Status403Forbidden, http);
            }

            var actorId = GetActorId(principal);
            if (!actorId.HasValue) return Results.Unauthorized();

            var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
            if (ticket is null)
            {
                return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", StatusCodes.Status404NotFound, http);
            }

            var comment = new TicketComment
            {
                OrganizationId = ticket.OrganizationId,
                TicketId = ticket.Id,
                AuthorUserId = actorId.Value,
                Body = request.Body.Trim(),
                IsInternal = request.IsInternal
            };

            db.TicketComments.Add(comment);
            db.TicketHistories.Add(new TicketHistory
            {
                OrganizationId = ticket.OrganizationId,
                TicketId = ticket.Id,
                ActorUserId = actorId,
                EventType = "CommentAdded",
                NewValue = request.IsInternal ? "InternalNote" : "PublicComment"
            });
            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = ticket.OrganizationId,
                ActorUserId = actorId,
                Action = "TicketCommentAdded",
                EntityType = nameof(TicketComment),
                EntityId = comment.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/tickets/{ticketId}/comments/{comment.Id}", new
            {
                comment.Id,
                comment.TicketId,
                comment.Body,
                comment.IsInternal,
                comment.CreatedAt
            });
        })
        .RequireAuthorization(Permissions.TicketRead);

        group.MapGet("/attachments", async (
            Guid ticketId,
            IApplicationDbContext db,
            HttpContext http,
            CancellationToken ct) =>
        {
            if (!await db.Tickets.AnyAsync(t => t.Id == ticketId, ct))
            {
                return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", StatusCodes.Status404NotFound, http);
            }

            var items = await db.TicketAttachments
                .AsNoTracking()
                .Where(a => a.TicketId == ticketId)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new
                {
                    a.Id,
                    a.TicketId,
                    a.FileName,
                    a.ContentType,
                    a.SizeBytes,
                    UploadedByName = a.UploadedBy.FullName,
                    a.CreatedAt
                })
                .ToListAsync(ct);

            return Results.Ok(items);
        })
        .RequireAuthorization(Permissions.TicketRead);

        group.MapPost("/attachments", async (
            Guid ticketId,
            IFormFile file,
            IApplicationDbContext db,
            IFileStorageService storage,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            if (file is null || file.Length <= 0)
            {
                return ErrorResult("A non-empty file is required.", "VALIDATION_ERROR", StatusCodes.Status400BadRequest, http);
            }

            if (file.Length > MaxFileSizeBytes)
            {
                return ErrorResult("File exceeds 10 MB limit.", "FILE_TOO_LARGE", StatusCodes.Status400BadRequest, http);
            }

            var safeName = Path.GetFileName(file.FileName);
            var ext = Path.GetExtension(safeName);
            if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            {
                return ErrorResult("File type is not allowed.", "INVALID_FILE_TYPE", StatusCodes.Status400BadRequest, http);
            }

            var actorId = GetActorId(principal);
            if (!actorId.HasValue) return Results.Unauthorized();

            var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
            if (ticket is null)
            {
                return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", StatusCodes.Status404NotFound, http);
            }

            await using var stream = file.OpenReadStream();
            var storageKey = await storage.SaveAsync(ticket.OrganizationId, safeName, stream, ct);

            var attachment = new TicketAttachment
            {
                OrganizationId = ticket.OrganizationId,
                TicketId = ticket.Id,
                UploadedByUserId = actorId.Value,
                FileName = safeName,
                ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                SizeBytes = file.Length,
                StorageKey = storageKey
            };

            db.TicketAttachments.Add(attachment);
            db.TicketHistories.Add(new TicketHistory
            {
                OrganizationId = ticket.OrganizationId,
                TicketId = ticket.Id,
                ActorUserId = actorId,
                EventType = "AttachmentAdded",
                NewValue = safeName
            });
            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = ticket.OrganizationId,
                ActorUserId = actorId,
                Action = "TicketAttachmentUploaded",
                EntityType = nameof(TicketAttachment),
                EntityId = attachment.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/tickets/{ticketId}/attachments/{attachment.Id}", new
            {
                attachment.Id,
                attachment.TicketId,
                attachment.FileName,
                attachment.ContentType,
                attachment.SizeBytes,
                attachment.CreatedAt
            });
        })
        .DisableAntiforgery()
        .RequireAuthorization(Permissions.TicketRead);

        group.MapGet("/attachments/{attachmentId:guid}/download", async (
            Guid ticketId,
            Guid attachmentId,
            IApplicationDbContext db,
            IFileStorageService storage,
            HttpContext http,
            CancellationToken ct) =>
        {
            var attachment = await db.TicketAttachments
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == attachmentId && a.TicketId == ticketId, ct);

            if (attachment is null)
            {
                return ErrorResult("Attachment not found.", "ATTACHMENT_NOT_FOUND", StatusCodes.Status404NotFound, http);
            }

            var stream = await storage.OpenReadAsync(attachment.StorageKey, ct);
            if (stream is null)
            {
                return ErrorResult("Stored file not found.", "FILE_NOT_FOUND", StatusCodes.Status404NotFound, http);
            }

            return Results.File(stream, attachment.ContentType, attachment.FileName);
        })
        .RequireAuthorization(Permissions.TicketRead);

        group.MapGet("/history", async (
            Guid ticketId,
            IApplicationDbContext db,
            HttpContext http,
            CancellationToken ct) =>
        {
            if (!await db.Tickets.AnyAsync(t => t.Id == ticketId, ct))
            {
                return ErrorResult("Ticket not found.", "TICKET_NOT_FOUND", StatusCodes.Status404NotFound, http);
            }

            var history = await db.TicketHistories
                .AsNoTracking()
                .Where(h => h.TicketId == ticketId)
                .OrderByDescending(h => h.CreatedAt)
                .Select(h => new
                {
                    h.Id,
                    h.EventType,
                    h.OldValue,
                    h.NewValue,
                    h.Notes,
                    ActorName = h.Actor != null ? h.Actor.FullName : "System",
                    h.CreatedAt
                })
                .ToListAsync(ct);

            return Results.Ok(history);
        })
        .RequireAuthorization(Permissions.TicketRead);

        return apiV1;
    }

    private static bool CanUseInternalNotes(ClaimsPrincipal principal) =>
        principal.IsInRole("Super Admin") || principal.HasClaim("permission", Permissions.TicketUpdate);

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
