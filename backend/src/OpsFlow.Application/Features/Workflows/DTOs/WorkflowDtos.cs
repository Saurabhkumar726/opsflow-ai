namespace OpsFlow.Application.Features.Workflows.DTOs;

public sealed record WorkflowConditionDto(
    string Field,
    string Operator,
    string Value,
    int? TargetStepOrder);

public sealed record WorkflowActionDto(
    string ActionType,
    string ParametersJson);

public sealed record WorkflowStepDto(
    int StepOrder,
    string Name,
    string NodeType,
    string? ConfigJson,
    int? NextStepOrder,
    IReadOnlyList<WorkflowConditionDto>? Conditions,
    IReadOnlyList<WorkflowActionDto>? Actions);

public sealed record CreateWorkflowRequest(
    string Name,
    string? Description,
    string TriggerType,
    string? DefinitionJson,
    IReadOnlyList<WorkflowStepDto> Steps);

public sealed record ExecuteWorkflowRequest(Guid TicketId);
