using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class EscalationRule : TenantEntity
{
    public Guid SLAPolicyId { get; set; }
    public int ThresholdPercent { get; set; } // 70 | 85 | 95 | 100
    public string ActionType { get; set; } = string.Empty; // NotifyAgent | NotifyManager | Escalate | MarkBreached
    public string NotifyRoleName { get; set; } = string.Empty;

    public SLAPolicy SLAPolicy { get; set; } = null!;
}
