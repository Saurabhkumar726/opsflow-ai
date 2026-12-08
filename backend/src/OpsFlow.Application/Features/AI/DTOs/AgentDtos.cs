namespace OpsFlow.Application.Features.AI.DTOs;

public sealed record AgentRunRequest(
    string Goal,
    Guid? TicketId = null);

public sealed record AgentToolCallTrace(
    string ToolName,
    string ArgumentsJson,
    string ResultSummary,
    bool Succeeded);

public sealed record AgentToolDescriptor(
    string Name,
    string Description,
    string RequiredPermission);

public sealed record AgentRunResult(
    string Answer,
    IReadOnlyList<AgentToolCallTrace> ToolCalls,
    int Iterations,
    string Provider);
