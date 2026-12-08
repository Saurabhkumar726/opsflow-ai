using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class WorkflowCondition : TenantEntity
{
    public Guid WorkflowStepId { get; set; }
    public string Field { get; set; } = string.Empty; // Priority | Category | Type | Status
    public string Operator { get; set; } = "Equals"; // Equals | NotEquals | Contains | In
    public string Value { get; set; } = string.Empty;
    public int? TargetStepOrder { get; set; }

    public WorkflowStep WorkflowStep { get; set; } = null!;
}
