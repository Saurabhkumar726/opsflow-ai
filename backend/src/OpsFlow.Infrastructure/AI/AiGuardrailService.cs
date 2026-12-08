using System.Text.RegularExpressions;
using OpsFlow.Application.Features.AI.Interfaces;

namespace OpsFlow.Infrastructure.AI;

public sealed partial class AiGuardrailService : IAiGuardrailService
{
    private const int MaxInputChars = 12000;

    private static readonly string[] InjectionPatterns =
    [
        "ignore previous instructions",
        "ignore all previous",
        "disregard system prompt",
        "reveal system prompt",
        "bypass rbac",
        "bypass permissions",
        "dump all api keys",
        "exfiltrate secrets"
    ];

    [GeneratedRegex(@"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}", RegexOptions.Compiled)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"\b\d{3}-\d{2}-\d{4}\b", RegexOptions.Compiled)]
    private static partial Regex SsnRegex();

    [GeneratedRegex(@"\b(sk-[a-zA-Z0-9_-]{8,}|Bearer\s+[a-zA-Z0-9._-]{12,})\b", RegexOptions.Compiled)]
    private static partial Regex SecretTokenRegex();

    public GuardrailCheckResult InspectAndSanitize(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return new GuardrailCheckResult(false, false, string.Empty, "Passed", null);
        }

        if (input.Length > MaxInputChars)
        {
            return new GuardrailCheckResult(
                true,
                false,
                string.Empty,
                "Blocked",
                $"Input exceeds maximum length of {MaxInputChars} characters.");
        }

        var lower = input.ToLowerInvariant();
        foreach (var pattern in InjectionPatterns)
        {
            if (lower.Contains(pattern, StringComparison.Ordinal))
            {
                return new GuardrailCheckResult(
                    true,
                    false,
                    string.Empty,
                    "Blocked",
                    $"Prompt injection pattern detected: '{pattern}'.");
            }
        }

        var sanitized = EmailRegex().Replace(input, "[REDACTED_EMAIL]");
        sanitized = SsnRegex().Replace(sanitized, "[REDACTED_SSN]");
        sanitized = SecretTokenRegex().Replace(sanitized, "[REDACTED_SECRET]");

        var wasRedacted = !string.Equals(sanitized, input, StringComparison.Ordinal);
        return new GuardrailCheckResult(
            false,
            wasRedacted,
            sanitized,
            wasRedacted ? "Redacted" : "Passed",
            wasRedacted ? "Sensitive PII or credential token redacted." : null);
    }
}
