using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;

namespace OpsFlow.API.Middleware;

public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ICurrentTenantService currentTenant)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var orgClaim = context.User.FindFirstValue("org_id");
            if (Guid.TryParse(orgClaim, out var tokenOrgId))
            {
                if (context.Request.Headers.TryGetValue("X-Organization-Id", out var headerValues) &&
                    Guid.TryParse(headerValues.FirstOrDefault(), out var headerOrgId) &&
                    headerOrgId != tokenOrgId)
                {
                    var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json";
                    var err = new ApiErrorResponse(
                        Success: false,
                        Message: "Cross-tenant access denied.",
                        Code: "TENANT_MISMATCH",
                        TraceId: traceId);
                    await context.Response.WriteAsync(JsonSerializer.Serialize(err));
                    return;
                }

                currentTenant.SetOrganizationId(tokenOrgId);
            }
        }

        await _next(context);
    }
}
