using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class TicketSLA : TenantEntity
{
    public Guid TicketId { get; set; }
    public Guid SLAPolicyId { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime ResponseDueAtUtc { get; set; }
    public DateTime ResolutionDueAtUtc { get; set; }
    public DateTime? FirstRespondedAtUtc { get; set; }
    public DateTime? PausedAtUtc { get; set; }
    public int TotalPausedMinutes { get; set; }
    public int LastThresholdReached { get; set; }
    public bool IsBreached { get; set; }
    public DateTime? BreachedAtUtc { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public SLAPolicy SLAPolicy { get; set; } = null!;
    public ICollection<SLAEvent> Events { get; set; } = new List<SLAEvent>();
}
