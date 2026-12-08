using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class WorkflowExecutionLog : TenantEntity
{
    public Guid WorkflowExecutionId { get; set; }
    public Guid? WorkflowStepId { get; set; }
    public string StepName { get; set; } = string.Empty;
    public string NodeType { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty; // Executed | ConditionMatched | ConditionSkipped | Waiting | Failed
    public string? Details { get; set; }
    public DateTime ExecutedAtUtc { get; set; } = DateTime.UtcNow;

    public WorkflowExecution WorkflowExecution { get; set; } = null!;
}
