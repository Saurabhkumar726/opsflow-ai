using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class WorkflowExecution : TenantEntity
{
    public Guid WorkflowId { get; set; }
    public Guid? TicketId { get; set; }
    public string TriggerType { get; set; } = string.Empty;
    public string Status { get; set; } = "Running"; // Running | Completed | WaitingApproval | Failed
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public string? ErrorMessage { get; set; }

    public Workflow Workflow { get; set; } = null!;
    public Ticket? Ticket { get; set; }
    public ICollection<WorkflowExecutionLog> Logs { get; set; } = new List<WorkflowExecutionLog>();
}
