using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public class ApprovalDecision : TenantEntity
{
    public Guid ApprovalRequestId { get; set; }
    public ApprovalRequest ApprovalRequest { get; set; } = null!;

    public Guid? ApproverUserId { get; set; }
    public int StepOrder { get; set; } = 1;
    public string Decision { get; set; } = "Pending"; // Pending | Approved | Rejected
    public string? Comment { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
}
