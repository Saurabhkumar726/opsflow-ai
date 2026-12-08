using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public class AiExecutionLog : TenantEntity
{
    public Guid? UserId { get; set; }
    public string Feature { get; set; } = string.Empty; // Triage | Summarize | SuggestReply | RagAsk | AgentRun
    public string Provider { get; set; } = string.Empty;
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public int LatencyMs { get; set; }
    public string GuardrailStatus { get; set; } = "Passed"; // Passed | Redacted | Blocked
    public string? GuardrailReason { get; set; }
    public string Outcome { get; set; } = "Succeeded"; // Succeeded | Blocked | Failed
}
