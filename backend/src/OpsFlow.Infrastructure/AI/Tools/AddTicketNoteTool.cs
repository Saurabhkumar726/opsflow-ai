using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.AI.Interfaces;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.AI.Tools;

public sealed class AddTicketNoteTool : IAgentTool
{
    private readonly IApplicationDbContext _db;

    public AddTicketNoteTool(IApplicationDbContext db)
    {
        _db = db;
    }

    public string Name => "add_ticket_note";
    public string Description => "Add an internal agent note to a ticket.";
    public string RequiredPermission => Permissions.TicketUpdate;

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

        var note = arguments.TryGetProperty("note", out var noteEl) ? noteEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(note))
        {
            return "Note text is required.";
        }

        var ticketExists = await _db.Tickets.AnyAsync(t => t.OrganizationId == organizationId && t.Id == ticketId, cancellationToken);
        if (!ticketExists)
        {
            return "Ticket not found in current organization.";
        }

        var rawUserId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(rawUserId, out var actorId))
        {
            return "Authenticated user ID is required to post a note.";
        }

        _db.TicketComments.Add(new TicketComment
        {
            OrganizationId = organizationId,
            TicketId = ticketId,
            AuthorUserId = actorId,
            Body = note.Trim(),
            IsInternal = true
        });

        await _db.SaveChangesAsync(cancellationToken);
        return "Internal note added to ticket.";
    }
}
