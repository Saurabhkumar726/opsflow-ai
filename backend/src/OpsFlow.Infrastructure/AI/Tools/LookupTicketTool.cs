using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.AI.Interfaces;

namespace OpsFlow.Infrastructure.AI.Tools;

public sealed class LookupTicketTool : IAgentTool
{
    private readonly IApplicationDbContext _db;

    public LookupTicketTool(IApplicationDbContext db)
    {
        _db = db;
    }

    public string Name => "lookup_ticket";
    public string Description => "Retrieve ticket details, status, priority, category, and SLA status by ticketId.";
    public string RequiredPermission => Permissions.TicketRead;

    public async Task<string> ExecuteAsync(
        Guid organizationId,
        ClaimsPrincipal user,
        JsonElement arguments,
        CancellationToken cancellationToken = default)
    {
        if (!arguments.TryGetProperty("ticketId", out var idEl) || !Guid.TryParse(idEl.GetString(), out var ticketId))
        {
            return "Valid ticketId GUID is required.";
        }

        var ticket = await _db.Tickets
            .AsNoTracking()
            .Where(t => t.OrganizationId == organizationId && t.Id == ticketId)
            .Select(t => new { t.TicketNumber, t.Title, t.Type, t.Category, t.Priority, t.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (ticket is null)
        {
            return "Ticket not found in current organization.";
        }

        var sla = await _db.TicketSLAs
            .AsNoTracking()
            .Where(s => s.OrganizationId == organizationId && s.TicketId == ticketId)
            .Select(s => new { s.IsBreached, s.ResolutionDueAtUtc })
            .FirstOrDefaultAsync(cancellationToken);

        return sla is null
            ? $"{ticket.TicketNumber} ({ticket.Type}): '{ticket.Title}' | Category={ticket.Category}, Priority={ticket.Priority}, Status={ticket.Status}."
            : $"{ticket.TicketNumber} ({ticket.Type}): '{ticket.Title}' | Category={ticket.Category}, Priority={ticket.Priority}, Status={ticket.Status}, SLA={(sla.IsBreached ? "Breached" : "OnTrack")}.";
    }
}
