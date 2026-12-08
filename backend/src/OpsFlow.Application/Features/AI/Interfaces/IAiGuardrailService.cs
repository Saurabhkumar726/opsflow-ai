namespace OpsFlow.Application.Features.AI.Interfaces;

public sealed record GuardrailCheckResult(
    bool IsBlocked,
    bool WasRedacted,
    string SanitizedText,
    string Status,
    string? Reason);

public interface IAiGuardrailService
{
    GuardrailCheckResult InspectAndSanitize(string input);
}
