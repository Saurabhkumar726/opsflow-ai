namespace OpsFlow.Application.Features.AI.DTOs;

public sealed record RagAskRequest(string Question, int TopK = 4);

public sealed record RagCitationDto(
    Guid SourceId,
    string SourceType,
    string SourceTitle,
    string Snippet,
    double Score);

public sealed record RagAnswerResult(
    string Answer,
    IReadOnlyList<RagCitationDto> Citations,
    string Provider);

public sealed record RagReindexResult(
    int ArticlesIndexed,
    int DocumentsIndexed,
    int TotalChunks);
