using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.Organizations.DTOs;
using OpsFlow.Domain.Entities;

namespace OpsFlow.API.Endpoints;

public static class OrganizationEndpoints
{
    public static RouteGroupBuilder MapOrganizationEndpoints(this RouteGroupBuilder apiV1)
    {
        // --- Organization Settings ---
        apiV1.MapGet("/organization", async (
            IApplicationDbContext db,
            ICurrentTenantService currentTenant,
            HttpContext http,
            CancellationToken ct) =>
        {
            var orgId = currentTenant.OrganizationId;
            var org = await db.Organizations
                .AsNoTracking()
                .Where(o => o.Id == orgId)
                .Select(o => new { o.Id, o.Name, o.Slug, o.TimeZone, o.Currency, o.Language, o.IsActive })
                .FirstOrDefaultAsync(ct);

            return org is null
                ? ErrorResult("Organization not found.", "ORG_NOT_FOUND", StatusCodes.Status404NotFound, http)
                : Results.Ok(org);
        })
        .WithTags("Organization")
        .RequireAuthorization();

        apiV1.MapPut("/organization", async (
            UpdateOrganizationRequest request,
            IValidator<UpdateOrganizationRequest> validator,
            IApplicationDbContext db,
            ICurrentTenantService currentTenant,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid) return ValidationError(validation, http);

            var orgId = currentTenant.OrganizationId;
            var org = await db.Organizations.FirstOrDefaultAsync(o => o.Id == orgId, ct);
            if (org is null) return ErrorResult("Organization not found.", "ORG_NOT_FOUND", StatusCodes.Status404NotFound, http);

            org.Name = request.Name.Trim();
            org.TimeZone = request.TimeZone.Trim();
            org.Currency = request.Currency.Trim().ToUpperInvariant();
            org.Language = request.Language.Trim();

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = org.Id,
                ActorUserId = GetActorId(principal),
                Action = "OrganizationUpdated",
                EntityType = nameof(Organization),
                EntityId = org.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { org.Id, org.Name, org.Slug, org.TimeZone, org.Currency, org.Language, org.IsActive });
        })
        .WithTags("Organization")
        .RequireAuthorization(Permissions.UserUpdate);

        // --- Departments ---
        apiV1.MapGet("/departments", async (IApplicationDbContext db, CancellationToken ct) =>
        {
            var items = await db.Departments
                .AsNoTracking()
                .OrderBy(d => d.Name)
                .Select(d => new { d.Id, d.Name, d.Code, d.Description, TeamCount = d.Teams.Count(t => !t.IsDeleted) })
                .ToListAsync(ct);

            return Results.Ok(items);
        })
        .WithTags("Departments")
        .RequireAuthorization(Permissions.UserRead);

        apiV1.MapPost("/departments", async (
            CreateDepartmentRequest request,
            IValidator<CreateDepartmentRequest> validator,
            IApplicationDbContext db,
            ICurrentTenantService currentTenant,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid) return ValidationError(validation, http);

            var orgId = currentTenant.OrganizationId!.Value;
            var normalizedCode = request.Code.Trim().ToUpperInvariant();
            var exists = await db.Departments.AnyAsync(d => d.Code == normalizedCode, ct);
            if (exists) return ErrorResult("Department code already exists.", "DEPARTMENT_CODE_EXISTS", StatusCodes.Status409Conflict, http);

            var dept = new Department
            {
                OrganizationId = orgId,
                Name = request.Name.Trim(),
                Code = normalizedCode,
                Description = request.Description?.Trim()
            };

            db.Departments.Add(dept);
            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = orgId,
                ActorUserId = GetActorId(principal),
                Action = "DepartmentCreated",
                EntityType = nameof(Department),
                EntityId = dept.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/departments/{dept.Id}", new { dept.Id, dept.Name, dept.Code, dept.Description });
        })
        .WithTags("Departments")
        .RequireAuthorization(Permissions.UserCreate);

        apiV1.MapPut("/departments/{id:guid}", async (
            Guid id,
            UpdateDepartmentRequest request,
            IValidator<UpdateDepartmentRequest> validator,
            IApplicationDbContext db,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid) return ValidationError(validation, http);

            var dept = await db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct);
            if (dept is null) return ErrorResult("Department not found.", "DEPARTMENT_NOT_FOUND", StatusCodes.Status404NotFound, http);

            var normalizedCode = request.Code.Trim().ToUpperInvariant();
            var codeConflict = await db.Departments.AnyAsync(d => d.Id != id && d.Code == normalizedCode, ct);
            if (codeConflict) return ErrorResult("Department code already exists.", "DEPARTMENT_CODE_EXISTS", StatusCodes.Status409Conflict, http);

            dept.Name = request.Name.Trim();
            dept.Code = normalizedCode;
            dept.Description = request.Description?.Trim();

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = dept.OrganizationId,
                ActorUserId = GetActorId(principal),
                Action = "DepartmentUpdated",
                EntityType = nameof(Department),
                EntityId = dept.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { dept.Id, dept.Name, dept.Code, dept.Description });
        })
        .WithTags("Departments")
        .RequireAuthorization(Permissions.UserUpdate);

        // --- Teams & Members ---
        apiV1.MapGet("/teams", async (IApplicationDbContext db, CancellationToken ct) =>
        {
            var teams = await db.Teams
                .AsNoTracking()
                .OrderBy(t => t.Name)
                .Select(t => new
                {
                    t.Id,
                    t.Name,
                    t.Description,
                    t.DepartmentId,
                    DepartmentName = t.Department != null ? t.Department.Name : null,
                    MemberCount = t.Members.Count(m => !m.IsDeleted)
                })
                .ToListAsync(ct);

            return Results.Ok(teams);
        })
        .WithTags("Teams")
        .RequireAuthorization(Permissions.UserRead);

        apiV1.MapPost("/teams", async (
            CreateTeamRequest request,
            IValidator<CreateTeamRequest> validator,
            IApplicationDbContext db,
            ICurrentTenantService currentTenant,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid) return ValidationError(validation, http);

            var orgId = currentTenant.OrganizationId!.Value;
            if (request.DepartmentId.HasValue)
            {
                var deptExists = await db.Departments.AnyAsync(d => d.Id == request.DepartmentId.Value, ct);
                if (!deptExists) return ErrorResult("Department not found.", "DEPARTMENT_NOT_FOUND", StatusCodes.Status404NotFound, http);
            }

            var nameExists = await db.Teams.AnyAsync(t => t.Name == request.Name.Trim(), ct);
            if (nameExists) return ErrorResult("Team name already exists.", "TEAM_EXISTS", StatusCodes.Status409Conflict, http);

            var team = new Team
            {
                OrganizationId = orgId,
                DepartmentId = request.DepartmentId,
                Name = request.Name.Trim(),
                Description = request.Description?.Trim()
            };

            db.Teams.Add(team);
            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = orgId,
                ActorUserId = GetActorId(principal),
                Action = "TeamCreated",
                EntityType = nameof(Team),
                EntityId = team.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/teams/{team.Id}", new { team.Id, team.Name, team.Description, team.DepartmentId });
        })
        .WithTags("Teams")
        .RequireAuthorization(Permissions.UserCreate);

        apiV1.MapPost("/teams/{teamId:guid}/members", async (
            Guid teamId,
            AddTeamMemberRequest request,
            IApplicationDbContext db,
            HttpContext http,
            CancellationToken ct) =>
        {
            var team = await db.Teams.FirstOrDefaultAsync(t => t.Id == teamId, ct);
            if (team is null) return ErrorResult("Team not found.", "TEAM_NOT_FOUND", StatusCodes.Status404NotFound, http);

            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == request.UserId, ct);
            if (user is null) return ErrorResult("User not found.", "USER_NOT_FOUND", StatusCodes.Status404NotFound, http);

            var existing = await db.TeamMembers.FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == request.UserId, ct);
            if (existing is null)
            {
                db.TeamMembers.Add(new TeamMember
                {
                    OrganizationId = team.OrganizationId,
                    TeamId = teamId,
                    UserId = user.Id,
                    IsLead = request.IsLead
                });
            }
            else
            {
                existing.IsLead = request.IsLead;
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { message = "Team member saved.", teamId, userId = user.Id, isLead = request.IsLead });
        })
        .WithTags("Teams")
        .RequireAuthorization(Permissions.UserUpdate);

        // --- User Invitations & Status ---
        apiV1.MapPost("/users/invite", async (
            InviteUserRequest request,
            IValidator<InviteUserRequest> validator,
            IApplicationDbContext db,
            ICurrentTenantService currentTenant,
            IPasswordHasher<User> passwordHasher,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid) return ValidationError(validation, http);

            var orgId = currentTenant.OrganizationId!.Value;
            var email = request.Email.Trim().ToLowerInvariant();

            var emailExists = await db.Users.AnyAsync(u => u.Email == email, ct);
            if (emailExists) return ErrorResult("User with this email already exists.", "EMAIL_EXISTS", StatusCodes.Status409Conflict, http);

            var role = await db.Roles.FirstOrDefaultAsync(
                r => r.Id == request.RoleId && (r.OrganizationId == null || r.OrganizationId == orgId),
                ct);
            if (role is null) return ErrorResult("Role not found.", "ROLE_NOT_FOUND", StatusCodes.Status404NotFound, http);

            if (role.Name == "Super Admin" && !principal.IsInRole("Super Admin"))
            {
                return ErrorResult("Only Super Admin can invite Super Admin users.", "FORBIDDEN_ROLE", StatusCodes.Status403Forbidden, http);
            }

            var user = new User
            {
                OrganizationId = orgId,
                Email = email,
                FullName = request.FullName.Trim(),
                IsEmailVerified = true,
                IsActive = true
            };
            user.PasswordHash = passwordHasher.HashPassword(user, request.TemporaryPassword);

            db.Users.Add(user);
            db.UserRoles.Add(new UserRole
            {
                OrganizationId = orgId,
                UserId = user.Id,
                RoleId = role.Id
            });

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = orgId,
                ActorUserId = GetActorId(principal),
                Action = "UserInvited",
                EntityType = nameof(User),
                EntityId = user.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/users/{user.Id}", new
            {
                user.Id,
                user.OrganizationId,
                user.Email,
                user.FullName,
                user.IsActive,
                Roles = new[] { role.Name }
            });
        })
        .WithTags("Users")
        .RequireAuthorization(Permissions.UserCreate);

        apiV1.MapPatch("/users/{userId:guid}/status", async (
            Guid userId,
            UpdateUserStatusRequest request,
            IApplicationDbContext db,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
            if (user is null) return ErrorResult("User not found.", "USER_NOT_FOUND", StatusCodes.Status404NotFound, http);

            user.IsActive = request.IsActive;
            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = user.OrganizationId,
                ActorUserId = GetActorId(principal),
                Action = request.IsActive ? "UserEnabled" : "UserDisabled",
                EntityType = nameof(User),
                EntityId = user.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { user.Id, user.IsActive });
        })
        .WithTags("Users")
        .RequireAuthorization(Permissions.UserUpdate);

        // --- Self-Service Profile ---
        apiV1.MapGet("/profile", async (
            ClaimsPrincipal principal,
            IApplicationDbContext db,
            HttpContext http,
            CancellationToken ct) =>
        {
            var userId = GetActorId(principal);
            if (!userId.HasValue) return Results.Unauthorized();

            var profile = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId.Value)
                .Select(u => new
                {
                    u.Id,
                    u.OrganizationId,
                    u.Email,
                    u.FullName,
                    u.IsEmailVerified,
                    u.LastLoginAtUtc,
                    Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
                })
                .FirstOrDefaultAsync(ct);

            return profile is null
                ? ErrorResult("Profile not found.", "USER_NOT_FOUND", StatusCodes.Status404NotFound, http)
                : Results.Ok(profile);
        })
        .WithTags("Profile")
        .RequireAuthorization();

        apiV1.MapPut("/profile", async (
            UpdateProfileRequest request,
            IValidator<UpdateProfileRequest> validator,
            ClaimsPrincipal principal,
            IApplicationDbContext db,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid) return ValidationError(validation, http);

            var userId = GetActorId(principal);
            if (!userId.HasValue) return Results.Unauthorized();

            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId.Value, ct);
            if (user is null) return ErrorResult("Profile not found.", "USER_NOT_FOUND", StatusCodes.Status404NotFound, http);

            user.FullName = request.FullName.Trim();
            await db.SaveChangesAsync(ct);

            return Results.Ok(new { user.Id, user.Email, user.FullName });
        })
        .WithTags("Profile")
        .RequireAuthorization();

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
