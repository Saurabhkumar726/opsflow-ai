using System.Diagnostics;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Common.Security;
using OpsFlow.Domain.Entities;

namespace OpsFlow.API.Endpoints;

public sealed record AssignRoleRequest(Guid RoleId);

public static class RbacEndpoints
{
    public static RouteGroupBuilder MapRbacEndpoints(this RouteGroupBuilder apiV1)
    {
        apiV1.MapGet("/permissions", async (IApplicationDbContext db, CancellationToken ct) =>
        {
            var permissions = await db.Permissions
                .AsNoTracking()
                .OrderBy(p => p.Module)
                .ThenBy(p => p.Code)
                .Select(p => new { p.Id, p.Code, p.Module, p.Description })
                .ToListAsync(ct);

            return Results.Ok(permissions);
        })
        .WithTags("RBAC")
        .RequireAuthorization(Permissions.UserRead);

        apiV1.MapGet("/roles", async (
            IApplicationDbContext db,
            ICurrentTenantService currentTenant,
            CancellationToken ct) =>
        {
            var orgId = currentTenant.OrganizationId;
            var roles = await db.Roles
                .AsNoTracking()
                .Where(r => r.OrganizationId == null || r.OrganizationId == orgId)
                .OrderBy(r => r.Name)
                .Select(r => new
                {
                    r.Id,
                    r.Name,
                    r.Description,
                    r.IsSystemRole,
                    Permissions = r.RolePermissions.Select(rp => rp.Permission.Code).ToList()
                })
                .ToListAsync(ct);

            return Results.Ok(roles);
        })
        .WithTags("RBAC")
        .RequireAuthorization(Permissions.UserRead);

        // Tenant-filtered user listing: only returns users in the caller's OrganizationId.
        apiV1.MapGet("/users", async (IApplicationDbContext db, CancellationToken ct) =>
        {
            var users = await db.Users
                .AsNoTracking()
                .OrderBy(u => u.FullName)
                .Select(u => new
                {
                    u.Id,
                    u.OrganizationId,
                    u.Email,
                    u.FullName,
                    u.IsActive,
                    u.IsEmailVerified,
                    Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
                })
                .ToListAsync(ct);

            return Results.Ok(users);
        })
        .WithTags("Users")
        .RequireAuthorization(Permissions.UserRead);

        // Tenant-filtered user lookup (IDOR protection: returns 404 for users in another organization).
        apiV1.MapGet("/users/{userId:guid}", async (
            Guid userId,
            IApplicationDbContext db,
            HttpContext http,
            CancellationToken ct) =>
        {
            var user = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    u.Id,
                    u.OrganizationId,
                    u.Email,
                    u.FullName,
                    u.IsActive,
                    u.IsEmailVerified,
                    Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
                })
                .FirstOrDefaultAsync(ct);

            if (user is null)
            {
                var traceId = Activity.Current?.Id ?? http.TraceIdentifier;
                return Results.Json(
                    new ApiErrorResponse(false, "User not found.", "USER_NOT_FOUND", traceId),
                    statusCode: StatusCodes.Status404NotFound);
            }

            return Results.Ok(user);
        })
        .WithTags("Users")
        .RequireAuthorization(Permissions.UserRead);

        apiV1.MapPost("/users/{userId:guid}/roles", async (
            Guid userId,
            AssignRoleRequest request,
            IApplicationDbContext db,
            ICurrentTenantService currentTenant,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var traceId = Activity.Current?.Id ?? http.TraceIdentifier;
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
            if (user is null)
            {
                return Results.Json(
                    new ApiErrorResponse(false, "User not found.", "USER_NOT_FOUND", traceId),
                    statusCode: StatusCodes.Status404NotFound);
            }

            var role = await db.Roles.FirstOrDefaultAsync(
                r => r.Id == request.RoleId && (r.OrganizationId == null || r.OrganizationId == currentTenant.OrganizationId),
                ct);

            if (role is null)
            {
                return Results.Json(
                    new ApiErrorResponse(false, "Role not found.", "ROLE_NOT_FOUND", traceId),
                    statusCode: StatusCodes.Status404NotFound);
            }

            // Prevent privilege escalation to Super Admin by non-Super-Admin callers.
            if (role.Name == "Super Admin" && !principal.IsInRole("Super Admin"))
            {
                return Results.Json(
                    new ApiErrorResponse(false, "Only Super Admin can assign Super Admin role.", "FORBIDDEN_ROLE", traceId),
                    statusCode: StatusCodes.Status403Forbidden);
            }

            var alreadyAssigned = await db.UserRoles.AnyAsync(
                ur => ur.UserId == userId && ur.RoleId == request.RoleId, ct);

            if (!alreadyAssigned)
            {
                db.UserRoles.Add(new UserRole
                {
                    OrganizationId = user.OrganizationId,
                    UserId = user.Id,
                    RoleId = role.Id
                });

                db.AuditLogs.Add(new AuditLog
                {
                    OrganizationId = user.OrganizationId,
                    ActorUserId = Guid.TryParse(principal.FindFirstValue("sub"), out var actorId) ? actorId : null,
                    Action = "RoleAssigned",
                    EntityType = nameof(User),
                    EntityId = user.Id.ToString(),
                    DetailsJson = $"{{\"role\":\"{role.Name}\"}}",
                    TraceId = traceId
                });

                await db.SaveChangesAsync(ct);
            }

            return Results.Ok(new { message = "Role assigned.", userId = user.Id, role = role.Name });
        })
        .WithTags("RBAC")
        .RequireAuthorization(Permissions.UserUpdate);

        return apiV1;
    }
}
