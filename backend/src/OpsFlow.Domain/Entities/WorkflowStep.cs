using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class WorkflowStep : TenantEntity
{
    public Guid WorkflowId { get; set; }
    public int StepOrder { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NodeType { get; set; } = "Action"; // Trigger | Condition | Action | Approval | Delay | Notification | Assignment | Webhook | AIAction | End
    public string? ConfigJson { get; set; }
    public int? NextStepOrder { get; set; }

    public Workflow Workflow { get; set; } = null!;
    public ICollection<WorkflowCondition> Conditions { get; set; } = new List<WorkflowCondition>();
    public ICollection<WorkflowAction> Actions { get; set; } = new List<WorkflowAction>();
}
