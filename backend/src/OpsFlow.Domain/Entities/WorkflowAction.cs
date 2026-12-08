using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class WorkflowAction : TenantEntity
{
    public Guid WorkflowStepId { get; set; }
    public string ActionType { get; set; } = string.Empty; // SetStatus | SetPriority | AssignTeam | AddNote | NotifyRole | RequireApproval
    public string ParametersJson { get; set; } = "{}";

    public WorkflowStep WorkflowStep { get; set; } = null!;
}
