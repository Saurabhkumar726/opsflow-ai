using System.Security.Claims;
using System.Text.Json;
using OpsFlow.Application.Features.AI.DTOs;
using OpsFlow.Application.Features.AI.Interfaces;

namespace OpsFlow.Infrastructure.AI;

public sealed class AgentOrchestrator : IAgentOrchestrator
{
    private const int MaxIterations = 5;

    private readonly IReadOnlyDictionary<string, IAgentTool> _tools;
    private readonly ILlmClient _llm;

    public AgentOrchestrator(IEnumerable<IAgentTool> tools, ILlmClient llm)
    {
        _tools = tools.ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);
        _llm = llm;
    }

    public IReadOnlyList<AgentToolDescriptor> GetAvailableTools() =>
        _tools.Values
            .OrderBy(t => t.Name)
            .Select(t => new AgentToolDescriptor(t.Name, t.Description, t.RequiredPermission))
            .ToList();

    public async Task<AgentRunResult> RunAsync(
        Guid organizationId,
        ClaimsPrincipal user,
        AgentRunRequest request,
        CancellationToken cancellationToken = default)
    {
        var plannedCalls = BuildToolPlan(request);
        var traces = new List<AgentToolCallTrace>();
        var iterations = 0;

        foreach (var (toolName, argsJson) in plannedCalls.Take(MaxIterations))
        {
            iterations++;
            if (!_tools.TryGetValue(toolName, out var tool))
            {
                traces.Add(new AgentToolCallTrace(toolName, argsJson, "Tool not registered.", false));
                continue;
            }

            if (!HasPermission(user, tool.RequiredPermission))
            {
                traces.Add(new AgentToolCallTrace(
                    toolName,
                    argsJson,
                    $"Permission '{tool.RequiredPermission}' denied for current user.",
                    false));
                continue;
            }

            try
            {
                using var doc = JsonDocument.Parse(argsJson);
                var output = await tool.ExecuteAsync(organizationId, user, doc.RootElement, cancellationToken);
                traces.Add(new AgentToolCallTrace(toolName, argsJson, output, true));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                traces.Add(new AgentToolCallTrace(toolName, argsJson, $"Tool failed: {ex.Message}", false));
            }
        }

        var toolContext = traces.Count == 0
            ? "No tools were executed."
            : string.Join("\n", traces.Select(t => $"- {t.ToolName} ({(t.Succeeded ? "OK" : "Denied/Error")}): {t.ResultSummary}"));

        var completion = await _llm.CompleteAsync(new LlmCompletionRequest(
            "AgentSynthesis",
            "Synthesize a clear, concise response for the user based on the executed tool results. Do not invent facts outside the tool outputs.",
            $"Goal: {request.Goal}\n\nTool Results:\n{toolContext}",
            MaxTokens: 500,
            Temperature: 0.2), cancellationToken);

        var answer = completion.Provider == "OpsFlow-Heuristic-v1"
            ? BuildDeterministicAnswer(request.Goal, traces)
            : completion.Content.Trim();

        return new AgentRunResult(answer, traces, iterations, completion.Provider);
    }

    private static List<(string ToolName, string ArgsJson)> BuildToolPlan(AgentRunRequest request)
    {
        var plan = new List<(string, string)>();
        var lower = request.Goal.ToLowerInvariant();

        if (request.TicketId.HasValue)
        {
            plan.Add(("lookup_ticket", JsonSerializer.Serialize(new { ticketId = request.TicketId.Value })));
        }

        if (lower.Contains("approval") || lower.Contains("pending"))
        {
            plan.Add(("list_pending_approvals", "{}"));
        }

        if (lower.Contains("note") && request.TicketId.HasValue)
        {
            plan.Add(("add_ticket_note", JsonSerializer.Serialize(new
            {
                ticketId = request.TicketId.Value,
                note = $"[AI Copilot] Automated check for goal: {request.Goal}"
            })));
        }

        // Always include knowledge base lookup when searching runbooks/how-to or as primary context
        if (plan.Count == 0 || lower.Contains("how") || lower.Contains("vpn") || lower.Contains("runbook") || lower.Contains("guide") || lower.Contains("troubleshoot"))
        {
            plan.Add(("search_knowledge", JsonSerializer.Serialize(new { query = request.Goal })));
        }

        return plan;
    }

    private static bool HasPermission(ClaimsPrincipal user, string permission) =>
        user.HasClaim("permission", permission);

    private static string BuildDeterministicAnswer(string goal, IReadOnlyList<AgentToolCallTrace> traces)
    {
        if (traces.Count == 0)
        {
            return $"Completed analysis for '{goal}'.";
        }

        var lines = traces.Select(t => $"• {t.ToolName}: {t.ResultSummary}");
        return $"Agent completed {traces.Count} tool call(s) for \"{goal}\":\n{string.Join("\n", lines)}";
    }
}
