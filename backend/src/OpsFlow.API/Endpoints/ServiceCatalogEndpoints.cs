using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.ServiceCatalog.DTOs;
using OpsFlow.Domain.Entities;

namespace OpsFlow.API.Endpoints;

public static class ServiceCatalogEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static RouteGroupBuilder MapServiceCatalogEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/service-catalog").WithTags("ServiceCatalog");

        group.MapGet("/", async (
            IApplicationDbContext db,
            ICacheService cache,
            ICurrentTenantService currentTenant,
            CancellationToken ct) =>
        {
            var scope = $"catalog:{currentTenant.OrganizationId}";
            var catalogs = await cache.GetOrCreateAsync(scope, "all", async innerCt =>
                await db.ServiceCatalogs
                    .AsNoTracking()
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.DisplayOrder)
                    .ThenBy(c => c.Name)
                    .Select(c => new
                    {
                        c.Id,
                        c.Name,
                        c.Code,
                        c.Category,
                        c.Description,
                        c.DisplayOrder,
                        Items = c.Items
                            .Where(i => i.IsActive && !i.IsDeleted)
                            .OrderBy(i => i.Name)
                            .Select(i => new
                            {
                                i.Id,
                                i.Name,
                                i.Code,
                                i.Description,
                                i.DefaultPriority,
                                i.EstimatedFulfillmentHours,
                                i.RequiresApproval,
                                i.OwnerTeamId,
                                ActiveForm = i.FormDefinitions
                                    .Where(f => f.IsActive && !f.IsDeleted)
                                    .OrderByDescending(f => f.Version)
                                    .Select(f => new { f.Id, f.Version, f.SchemaJson })
                                    .FirstOrDefault()
                            })
                            .ToList()
                    })
                    .ToListAsync(innerCt),
                TimeSpan.FromMinutes(5),
                ct);

            return Results.Ok(catalogs);
        })
        .RequireAuthorization(Permissions.TicketRead);

        group.MapPost("/", async (
            CreateServiceCatalogRequest request,
            IValidator<CreateServiceCatalogRequest> validator,
            IApplicationDbContext db,
            ICacheService cache,
            ICurrentTenantService currentTenant,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid) return ValidationError(validation, http);

            var orgId = currentTenant.OrganizationId!.Value;
            var code = request.Code.Trim().ToUpperInvariant();
            if (await db.ServiceCatalogs.AnyAsync(c => c.Code == code, ct))
            {
                return ErrorResult("Catalog code already exists.", "CATALOG_CODE_EXISTS", StatusCodes.Status409Conflict, http);
            }

            var catalog = new Domain.Entities.ServiceCatalog
            {
                OrganizationId = orgId,
                Name = request.Name.Trim(),
                Code = code,
                Category = request.Category.Trim(),
                Description = request.Description?.Trim(),
                DisplayOrder = request.DisplayOrder,
                IsActive = true
            };

            db.ServiceCatalogs.Add(catalog);
            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = orgId,
                ActorUserId = GetActorId(principal),
                Action = "ServiceCatalogCreated",
                EntityType = nameof(Domain.Entities.ServiceCatalog),
                EntityId = catalog.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            await cache.InvalidateScopeAsync($"catalog:{orgId}", ct);
            return Results.Created($"/api/v1/service-catalog/{catalog.Id}", new { catalog.Id, catalog.Name, catalog.Code, catalog.Category });
        })
        .RequireAuthorization(Permissions.UserUpdate);

        group.MapPost("/items", async (
            CreateServiceItemRequest request,
            IValidator<CreateServiceItemRequest> validator,
            IApplicationDbContext db,
            ICacheService cache,
            ICurrentTenantService currentTenant,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid) return ValidationError(validation, http);

            var orgId = currentTenant.OrganizationId!.Value;
            var catalogExists = await db.ServiceCatalogs.AnyAsync(c => c.Id == request.ServiceCatalogId, ct);
            if (!catalogExists) return ErrorResult("Service catalog not found.", "CATALOG_NOT_FOUND", StatusCodes.Status404NotFound, http);

            if (request.OwnerTeamId.HasValue && !await db.Teams.AnyAsync(t => t.Id == request.OwnerTeamId.Value, ct))
            {
                return ErrorResult("Owner team not found.", "TEAM_NOT_FOUND", StatusCodes.Status404NotFound, http);
            }

            var code = request.Code.Trim().ToUpperInvariant();
            if (await db.ServiceItems.AnyAsync(i => i.Code == code, ct))
            {
                return ErrorResult("Service item code already exists.", "ITEM_CODE_EXISTS", StatusCodes.Status409Conflict, http);
            }

            var item = new ServiceItem
            {
                OrganizationId = orgId,
                ServiceCatalogId = request.ServiceCatalogId,
                OwnerTeamId = request.OwnerTeamId,
                Name = request.Name.Trim(),
                Code = code,
                Description = request.Description?.Trim(),
                DefaultPriority = request.DefaultPriority,
                EstimatedFulfillmentHours = request.EstimatedFulfillmentHours,
                RequiresApproval = request.RequiresApproval,
                IsActive = true
            };

            db.ServiceItems.Add(item);

            var schemaJson = JsonSerializer.Serialize(request.FormFields ?? [], JsonOptions);
            db.DynamicFormDefinitions.Add(new DynamicFormDefinition
            {
                OrganizationId = orgId,
                ServiceItemId = item.Id,
                Version = 1,
                SchemaJson = schemaJson,
                IsActive = true
            });

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = orgId,
                ActorUserId = GetActorId(principal),
                Action = "ServiceItemCreated",
                EntityType = nameof(ServiceItem),
                EntityId = item.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            await cache.InvalidateScopeAsync($"catalog:{orgId}", ct);
            return Results.Created($"/api/v1/service-catalog/items/{item.Id}", new { item.Id, item.Name, item.Code, item.DefaultPriority });
        })
        .RequireAuthorization(Permissions.UserUpdate);

        group.MapPut("/items/{itemId:guid}/form", async (
            Guid itemId,
            UpdateDynamicFormRequest request,
            IValidator<UpdateDynamicFormRequest> validator,
            IApplicationDbContext db,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid) return ValidationError(validation, http);

            var item = await db.ServiceItems.FirstOrDefaultAsync(i => i.Id == itemId, ct);
            if (item is null) return ErrorResult("Service item not found.", "ITEM_NOT_FOUND", StatusCodes.Status404NotFound, http);

            var existingForms = await db.DynamicFormDefinitions
                .Where(f => f.ServiceItemId == itemId)
                .ToListAsync(ct);

            var nextVersion = existingForms.Count == 0 ? 1 : existingForms.Max(f => f.Version) + 1;
            foreach (var f in existingForms)
            {
                f.IsActive = false;
            }

            var newForm = new DynamicFormDefinition
            {
                OrganizationId = item.OrganizationId,
                ServiceItemId = item.Id,
                Version = nextVersion,
                SchemaJson = JsonSerializer.Serialize(request.FormFields, JsonOptions),
                IsActive = true
            };
            db.DynamicFormDefinitions.Add(newForm);

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = item.OrganizationId,
                ActorUserId = GetActorId(principal),
                Action = "DynamicFormUpdated",
                EntityType = nameof(DynamicFormDefinition),
                EntityId = newForm.Id.ToString(),
                DetailsJson = $"{{\"serviceItemId\":\"{item.Id}\",\"version\":{nextVersion}}}",
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { newForm.Id, newForm.ServiceItemId, newForm.Version, newForm.SchemaJson });
        })
        .RequireAuthorization(Permissions.UserUpdate);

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
