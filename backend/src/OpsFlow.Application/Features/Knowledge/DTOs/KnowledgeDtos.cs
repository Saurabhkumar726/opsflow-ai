namespace OpsFlow.Application.Features.Knowledge.DTOs;

public sealed record SaveKnowledgeArticleRequest(
    string Title,
    string Category,
    string? Tags,
    string ContentMarkdown,
    bool Publish = false);
