using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class Workflow : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string TriggerType { get; set; } = "TicketCreated"; // TicketCreated | TicketUpdated | SlaWarning | Manual
    public int Version { get; set; } = 1;
    public bool IsPublished { get; set; }
    public bool IsActive { get; set; } = true;
    public string? DefinitionJson { get; set; }

    public ICollection<WorkflowStep> Steps { get; set; } = new List<WorkflowStep>();
    public ICollection<WorkflowExecution> Executions { get; set; } = new List<WorkflowExecution>();
}
