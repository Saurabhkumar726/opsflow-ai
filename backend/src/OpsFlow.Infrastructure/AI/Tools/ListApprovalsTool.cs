using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.AI.Interfaces;

namespace OpsFlow.Infrastructure.AI.Tools;

public sealed class ListApprovalsTool : IAgentTool
{
    private readonly IApplicationDbContext _db;

    public ListApprovalsTool(IApplicationDbContext db)
    {
        _db = db;
    }

    public string Name => "list_pending_approvals";
    public string Description => "List pending approval requests in the current organization.";
    public string RequiredPermission => Permissions.WorkflowRead;

    public async Task<string> ExecuteAsync(
        Guid organizationId,
        ClaimsPrincipal user,
        JsonElement arguments,
        CancellationToken cancellationToken = default)
    {
        var pending = await _db.ApprovalRequests
            .AsNoTracking()
            .Where(a => a.OrganizationId == organizationId && a.Status == "Pending")
            .OrderByDescending(a => a.CreatedAt)
            .Take(5)
            .Select(a => new { a.Title, a.ApprovalType, TicketNumber = a.Ticket.TicketNumber })
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
        {
            return "No pending approvals found.";
        }

        return string.Join("; ", pending.Select(p => $"{p.TicketNumber}: {p.Title} ({p.ApprovalType})"));
    }
}
