using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;

namespace OpsFlow.API.Endpoints;

public static class NotificationEndpoints
{
    public static RouteGroupBuilder MapNotificationEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/notifications").WithTags("Notifications").RequireAuthorization();

        group.MapGet("/", async (
            IApplicationDbContext db,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var userId = GetActorId(principal);
            if (!userId.HasValue)
            {
                return ErrorResult("User identity not found.", "UNAUTHORIZED", 401, http);
            }

            var items = await db.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId.Value)
                .OrderByDescending(n => n.CreatedAt)
                .Take(50)
                .Select(n => new
                {
                    n.Id,
                    n.Title,
                    n.Message,
                    n.Type,
                    n.EntityType,
                    n.EntityId,
                    n.IsRead,
                    n.ReadAtUtc,
                    n.CreatedAt
                })
                .ToListAsync(ct);

            var unreadCount = await db.Notifications
                .AsNoTracking()
                .CountAsync(n => n.UserId == userId.Value && !n.IsRead, ct);

            return Results.Ok(new { items, unreadCount });
        });

        group.MapPost("/{id:guid}/read", async (
            Guid id,
            IApplicationDbContext db,
            IDateTimeProvider clock,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var userId = GetActorId(principal);
            if (!userId.HasValue)
            {
                return ErrorResult("User identity not found.", "UNAUTHORIZED", 401, http);
            }

            var item = await db.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId.Value, ct);
            if (item is null)
            {
                return ErrorResult("Notification not found.", "NOTIFICATION_NOT_FOUND", 404, http);
            }

            if (!item.IsRead)
            {
                item.IsRead = true;
                item.ReadAtUtc = clock.UtcNow;
                await db.SaveChangesAsync(ct);
            }

            return Results.Ok(new { item.Id, item.IsRead, item.ReadAtUtc });
        });

        group.MapPost("/read-all", async (
            IApplicationDbContext db,
            IDateTimeProvider clock,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var userId = GetActorId(principal);
            if (!userId.HasValue)
            {
                return ErrorResult("User identity not found.", "UNAUTHORIZED", 401, http);
            }

            var unread = await db.Notifications
                .Where(n => n.UserId == userId.Value && !n.IsRead)
                .ToListAsync(ct);

            var now = clock.UtcNow;
            foreach (var item in unread)
            {
                item.IsRead = true;
                item.ReadAtUtc = now;
            }

            if (unread.Count > 0)
            {
                await db.SaveChangesAsync(ct);
            }

            return Results.Ok(new { markedCount = unread.Count });
        });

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
