namespace OpsFlow.Application.Features.AI.DTOs;

public sealed record TicketTriageResult(
    string SuggestedCategory,
    string SuggestedPriority,
    string SuggestedTeam,
    string Reasoning,
    double Confidence,
    string Provider);

public sealed record TicketSummaryResult(
    string Summary,
    IReadOnlyList<string> KeyPoints,
    string NextRecommendedAction,
    string Provider);

public sealed record SuggestedReplyResult(
    string DraftReply,
    string Tone,
    string Provider);

public sealed record SuggestReplyRequest(string? Tone = "Professional");

public sealed record SimilarTicketDto(
    Guid Id,
    string TicketNumber,
    string Title,
    string Category,
    string Priority,
    string Status);
