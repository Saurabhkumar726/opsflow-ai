using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Features.Sla.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;

namespace OpsFlow.Infrastructure.Sla;

public sealed class SlaService : ISlaService
{
    private readonly OpsFlowDbContext _db;
    private readonly IDateTimeProvider _clock;

    public SlaService(OpsFlowDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task AttachSlaAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        var policy = await _db.SLAPolicies.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p =>
                p.OrganizationId == ticket.OrganizationId &&
                p.Priority == ticket.Priority &&
                p.IsActive &&
                !p.IsDeleted,
                cancellationToken);

        if (policy is null) return;

        var now = _clock.UtcNow;
        var responseDue = now.AddMinutes(policy.ResponseTargetMinutes);
        var resolutionDue = now.AddMinutes(policy.ResolutionTargetMinutes);

        ticket.DueAtUtc = resolutionDue;

        var sla = new TicketSLA
        {
            OrganizationId = ticket.OrganizationId,
            TicketId = ticket.Id,
            SLAPolicyId = policy.Id,
            StartedAtUtc = now,
            ResponseDueAtUtc = responseDue,
            ResolutionDueAtUtc = resolutionDue
        };

        _db.TicketSLAs.Add(sla);
        _db.SLAEvents.Add(new SLAEvent
        {
            OrganizationId = ticket.OrganizationId,
            TicketSLAId = sla.Id,
            TicketId = ticket.Id,
            EventType = "Attached",
            ThresholdPercent = 0,
            Notes = $"Policy '{policy.Name}' attached (target {policy.ResolutionTargetMinutes}m)"
        });
    }

    public async Task HandleStatusChangeAsync(
        Ticket ticket,
        string oldStatus,
        string newStatus,
        CancellationToken cancellationToken = default)
    {
        var sla = await _db.TicketSLAs.IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.TicketId == ticket.Id && !s.IsDeleted, cancellationToken);

        if (sla is null) return;

        var now = _clock.UtcNow;

        if (!sla.FirstRespondedAtUtc.HasValue && oldStatus is "New" or "Triaged")
        {
            sla.FirstRespondedAtUtc = now;
        }

        if (newStatus == "Pending" && !sla.PausedAtUtc.HasValue)
        {
            sla.PausedAtUtc = now;
            _db.SLAEvents.Add(new SLAEvent
            {
                OrganizationId = ticket.OrganizationId,
                TicketSLAId = sla.Id,
                TicketId = ticket.Id,
                EventType = "Paused",
                ThresholdPercent = sla.LastThresholdReached,
                Notes = "SLA paused while ticket is Pending."
            });
        }
        else if (oldStatus == "Pending" && sla.PausedAtUtc.HasValue)
        {
            var pausedMinutes = Math.Max(0, (int)Math.Ceiling((now - sla.PausedAtUtc.Value).TotalMinutes));
            sla.TotalPausedMinutes += pausedMinutes;
            sla.ResponseDueAtUtc = sla.ResponseDueAtUtc.AddMinutes(pausedMinutes);
            sla.ResolutionDueAtUtc = sla.ResolutionDueAtUtc.AddMinutes(pausedMinutes);
            ticket.DueAtUtc = sla.ResolutionDueAtUtc;
            sla.PausedAtUtc = null;

            _db.SLAEvents.Add(new SLAEvent
            {
                OrganizationId = ticket.OrganizationId,
                TicketSLAId = sla.Id,
                TicketId = ticket.Id,
                EventType = "Resumed",
                ThresholdPercent = sla.LastThresholdReached,
                Notes = $"SLA resumed after {pausedMinutes}m paused."
            });
        }

        if (newStatus is "Resolved" or "Closed" && !sla.IsBreached)
        {
            _db.SLAEvents.Add(new SLAEvent
            {
                OrganizationId = ticket.OrganizationId,
                TicketSLAId = sla.Id,
                TicketId = ticket.Id,
                EventType = "Met",
                ThresholdPercent = sla.LastThresholdReached,
                Notes = $"Ticket {newStatus} within SLA."
            });
        }
    }

    public async Task<SlaEvaluationSummary> EvaluateActiveSlasAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var activeSlas = await _db.TicketSLAs.IgnoreQueryFilters()
            .Include(s => s.Ticket)
            .Where(s =>
                !s.IsDeleted &&
                !s.IsBreached &&
                s.PausedAtUtc == null &&
                s.Ticket.Status != "Resolved" &&
                s.Ticket.Status != "Closed" &&
                s.Ticket.Status != "Cancelled")
            .ToListAsync(cancellationToken);

        int warnings = 0, escalated = 0, breached = 0;

        foreach (var sla in activeSlas)
        {
            var totalSpanMinutes = (sla.ResolutionDueAtUtc - sla.StartedAtUtc).TotalMinutes - sla.TotalPausedMinutes;
            if (totalSpanMinutes <= 0) totalSpanMinutes = 1;

            var elapsedMinutes = (now - sla.StartedAtUtc).TotalMinutes - sla.TotalPausedMinutes;
            var pct = Math.Max(0, (elapsedMinutes / totalSpanMinutes) * 100.0);

            if (pct >= 70 && sla.LastThresholdReached < 70)
            {
                sla.LastThresholdReached = 70;
                warnings++;
                _db.SLAEvents.Add(new SLAEvent
                {
                    OrganizationId = sla.OrganizationId,
                    TicketSLAId = sla.Id,
                    TicketId = sla.TicketId,
                    EventType = "Warning70",
                    ThresholdPercent = 70,
                    Notes = "70% SLA consumed: notify assigned agent."
                });
            }

            if (pct >= 85 && sla.LastThresholdReached < 85)
            {
                sla.LastThresholdReached = 85;
                warnings++;
                _db.SLAEvents.Add(new SLAEvent
                {
                    OrganizationId = sla.OrganizationId,
                    TicketSLAId = sla.Id,
                    TicketId = sla.TicketId,
                    EventType = "Warning85",
                    ThresholdPercent = 85,
                    Notes = "85% SLA consumed: notify manager."
                });
            }

            if (pct >= 95 && sla.LastThresholdReached < 95)
            {
                sla.LastThresholdReached = 95;
                escalated++;
                if (sla.Ticket.Status != "Escalated")
                {
                    sla.Ticket.Status = "Escalated";
                }
                _db.SLAEvents.Add(new SLAEvent
                {
                    OrganizationId = sla.OrganizationId,
                    TicketSLAId = sla.Id,
                    TicketId = sla.TicketId,
                    EventType = "Escalate95",
                    ThresholdPercent = 95,
                    Notes = "95% SLA consumed: ticket escalated."
                });
            }

            if (pct >= 100 && !sla.IsBreached)
            {
                sla.LastThresholdReached = 100;
                sla.IsBreached = true;
                sla.BreachedAtUtc = now;
                breached++;

                _db.SLAEvents.Add(new SLAEvent
                {
                    OrganizationId = sla.OrganizationId,
                    TicketSLAId = sla.Id,
                    TicketId = sla.TicketId,
                    EventType = "Breach100",
                    ThresholdPercent = 100,
                    Notes = "100% SLA breached."
                });

                _db.AuditLogs.Add(new AuditLog
                {
                    OrganizationId = sla.OrganizationId,
                    Action = "SlaBreached",
                    EntityType = nameof(Ticket),
                    EntityId = sla.TicketId.ToString(),
                    DetailsJson = $"{{\"ticketNumber\":\"{sla.Ticket.TicketNumber}\"}}"
                });
            }
        }

        if (activeSlas.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return new SlaEvaluationSummary(activeSlas.Count, warnings, escalated, breached);
    }
}
