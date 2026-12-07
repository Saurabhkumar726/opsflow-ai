using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class SLAEvent : TenantEntity
{
    public Guid TicketSLAId { get; set; }
    public Guid TicketId { get; set; }
    public string EventType { get; set; } = string.Empty; // Attached | Paused | Resumed | Warning70 | Warning85 | Escalate95 | Breach100 | Met
    public int ThresholdPercent { get; set; }
    public string? Notes { get; set; }

    public TicketSLA TicketSLA { get; set; } = null!;
}
