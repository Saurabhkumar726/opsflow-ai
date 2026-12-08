using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public class ApprovalRequest : TenantEntity
{
    public Guid TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;
    public Guid? WorkflowExecutionId { get; set; }
    public WorkflowExecution? WorkflowExecution { get; set; }
    public int? WorkflowStepOrder { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ApprovalType { get; set; } = "Single"; // Single | Sequential | Parallel
    public string Status { get; set; } = "Pending"; // Pending | Approved | Rejected | Cancelled
    public int RequiredApprovals { get; set; } = 1;

    public Guid? RequestedByUserId { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public ICollection<ApprovalDecision> Decisions { get; set; } = new List<ApprovalDecision>();
}
