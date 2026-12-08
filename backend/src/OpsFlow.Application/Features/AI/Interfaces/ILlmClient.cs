namespace OpsFlow.Application.Features.AI.Interfaces;

public sealed record LlmCompletionRequest(
    string TaskType,
    string SystemPrompt,
    string UserPrompt,
    int MaxTokens = 600,
    double Temperature = 0.2,
    bool ExpectJson = false);

public sealed record LlmCompletionResult(
    string Content,
    string Provider,
    int PromptTokens,
    int CompletionTokens);

public interface ILlmClient
{
    Task<LlmCompletionResult> CompleteAsync(
        LlmCompletionRequest request,
        CancellationToken cancellationToken = default);
}
