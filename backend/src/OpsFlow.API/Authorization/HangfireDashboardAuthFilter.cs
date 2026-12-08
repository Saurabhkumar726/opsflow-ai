using Hangfire.Dashboard;
using OpsFlow.Application.Common.Security;

namespace OpsFlow.API.Authorization;

public sealed class HangfireDashboardAuthFilter : IDashboardAuthorizationFilter
{
    private readonly bool _isDevelopment;

    public HangfireDashboardAuthFilter(bool isDevelopment)
    {
        _isDevelopment = isDevelopment;
    }

    public bool Authorize(DashboardContext context)
    {
        if (_isDevelopment) return true;

        var http = context.GetHttpContext();
        return http.User.Identity?.IsAuthenticated == true
            && (http.User.IsInRole("Organization Admin")
                || http.User.HasClaim("permission", Permissions.AuditLogRead));
    }
}
