namespace OpsFlow.Infrastructure.AI;

public sealed class AiOptions
{
    public const string SectionName = "AiProvider";

    public string Provider { get; set; } = "Heuristic"; // Heuristic | OpenAI
    public string Endpoint { get; set; } = "https://api.openai.com/v1/chat/completions";
    public string? ApiKey { get; set; }
    public string Model { get; set; } = "gpt-4o-mini";
    public int TimeoutSeconds { get; set; } = 30;
}
