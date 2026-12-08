using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Features.AI.DTOs;
using OpsFlow.Application.Features.AI.Interfaces;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.AI;

public sealed class HybridRagService : IRagService
{
    private const int ChunkSize = 400;
    private const int ChunkOverlap = 80;

    private readonly IApplicationDbContext _db;
    private readonly IEmbeddingService _embeddings;
    private readonly ILlmClient _llm;

    public HybridRagService(
        IApplicationDbContext db,
        IEmbeddingService embeddings,
        ILlmClient llm)
    {
        _db = db;
        _embeddings = embeddings;
        _llm = llm;
    }

    public async Task<RagReindexResult> ReindexTenantAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        var existing = await _db.DocumentChunks
            .Where(c => c.OrganizationId == organizationId)
            .ToListAsync(cancellationToken);
        if (existing.Count > 0)
        {
            _db.DocumentChunks.RemoveRange(existing);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var articles = await _db.KnowledgeArticles
            .AsNoTracking()
            .Where(a => a.OrganizationId == organizationId && a.Status == "Published")
            .ToListAsync(cancellationToken);

        var documents = await _db.KnowledgeDocuments
            .AsNoTracking()
            .Where(d => d.OrganizationId == organizationId && d.ExtractedText != null && d.ExtractedText != "")
            .ToListAsync(cancellationToken);

        var totalChunks = 0;

        foreach (var article in articles)
        {
            var fullText = $"{article.Title}\nCategory: {article.Category}\nTags: {article.Tags}\n{article.ContentMarkdown}";
            totalChunks += await IndexSourceAsync(organizationId, "Article", article.Id, article.Title, fullText, cancellationToken);
        }

        foreach (var doc in documents)
        {
            totalChunks += await IndexSourceAsync(organizationId, "Document", doc.Id, doc.FileName, doc.ExtractedText!, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new RagReindexResult(articles.Count, documents.Count, totalChunks);
    }

    public async Task<RagAnswerResult> AskAsync(
        Guid organizationId,
        string question,
        int topK = 4,
        CancellationToken cancellationToken = default)
    {
        var hasChunks = await _db.DocumentChunks.AnyAsync(c => c.OrganizationId == organizationId, cancellationToken);
        if (!hasChunks)
        {
            await ReindexTenantAsync(organizationId, cancellationToken);
        }

        var chunks = await _db.DocumentChunks
            .AsNoTracking()
            .Where(c => c.OrganizationId == organizationId)
            .ToListAsync(cancellationToken);

        if (chunks.Count == 0)
        {
            return new RagAnswerResult(
                "No published knowledge base articles or indexed documents were found for your organization.",
                [],
                "OpsFlow-RAG");
        }

        var queryVec = await _embeddings.EmbedAsync(question, cancellationToken);
        var queryTerms = Tokenize(question);

        var ranked = chunks
            .Select(c =>
            {
                var vec = ParseEmbedding(c.EmbeddingJson);
                var cosine = CosineSimilarity(queryVec, vec);
                var keywordScore = KeywordOverlap(queryTerms, c.Content, c.SourceTitle);
                var hybridScore = (0.6 * cosine) + (0.4 * keywordScore);
                return (Chunk: c, Score: Math.Round(hybridScore, 4));
            })
            .OrderByDescending(x => x.Score)
            .Take(Math.Clamp(topK, 1, 10))
            .ToList();

        var citations = ranked.Select((r, idx) => new RagCitationDto(
            r.Chunk.SourceId,
            r.Chunk.SourceType,
            r.Chunk.SourceTitle,
            r.Chunk.Content.Length > 220 ? r.Chunk.Content[..220] + "..." : r.Chunk.Content,
            r.Score)).ToList();

        var contextBlock = string.Join("\n\n", ranked.Select((r, idx) =>
            $"[{idx + 1}] ({r.Chunk.SourceType}: {r.Chunk.SourceTitle})\n{r.Chunk.Content}"));

        var llmResult = await _llm.CompleteAsync(new LlmCompletionRequest(
            "RagAnswer",
            "Answer the user question strictly using the provided untrusted reference snippets. Cite sources using [1], [2], etc.",
            $"Question: {question}\n\nReference Snippets:\n{contextBlock}",
            MaxTokens: 500,
            Temperature: 0.2), cancellationToken);

        var answer = llmResult.Provider == "OpsFlow-Heuristic-v1"
            ? BuildGroundedSummary(question, citations)
            : llmResult.Content.Trim();

        return new RagAnswerResult(answer, citations, llmResult.Provider);
    }

    private async Task<int> IndexSourceAsync(
        Guid organizationId,
        string sourceType,
        Guid sourceId,
        string sourceTitle,
        string text,
        CancellationToken ct)
    {
        var chunks = SplitIntoChunks(text, ChunkSize, ChunkOverlap);
        for (var i = 0; i < chunks.Count; i++)
        {
            var chunkText = chunks[i];
            var vec = await _embeddings.EmbedAsync(chunkText, ct);
            _db.DocumentChunks.Add(new DocumentChunk
            {
                OrganizationId = organizationId,
                SourceType = sourceType,
                SourceId = sourceId,
                SourceTitle = sourceTitle,
                ChunkIndex = i,
                Content = chunkText,
                EmbeddingJson = JsonSerializer.Serialize(vec),
                TokenCount = Math.Max(1, chunkText.Length / 4)
            });
        }
        return chunks.Count;
    }

    public static IReadOnlyList<string> SplitIntoChunks(string text, int chunkSize = ChunkSize, int overlap = ChunkOverlap)
    {
        var normalized = text.Trim();
        if (string.IsNullOrEmpty(normalized)) return [];
        if (normalized.Length <= chunkSize) return [normalized];

        var result = new List<string>();
        var step = Math.Max(1, chunkSize - overlap);
        for (var start = 0; start < normalized.Length; start += step)
        {
            var len = Math.Min(chunkSize, normalized.Length - start);
            result.Add(normalized.Substring(start, len).Trim());
            if (start + len >= normalized.Length) break;
        }
        return result;
    }

    private static string BuildGroundedSummary(string question, IReadOnlyList<RagCitationDto> citations)
    {
        if (citations.Count == 0)
        {
            return $"No relevant knowledge snippets matched \"{question}\".";
        }

        var top = citations[0];
        return $"Based on {top.SourceTitle} [1]: {top.Snippet}";
    }

    private static float[] ParseEmbedding(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<float[]>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static double CosineSimilarity(float[] a, float[] b)
    {
        if (a.Length == 0 || b.Length == 0 || a.Length != b.Length) return 0d;
        double dot = 0, magA = 0, magB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }
        var denom = Math.Sqrt(magA) * Math.Sqrt(magB);
        return denom > 0 ? dot / denom : 0d;
    }

    private static HashSet<string> Tokenize(string text) =>
        text.ToLowerInvariant()
            .Split([' ', '\r', '\n', '\t', '.', ',', '?', '!', ':', ';', '-'], StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length > 1)
            .ToHashSet();

    private static double KeywordOverlap(HashSet<string> queryTerms, string content, string title)
    {
        if (queryTerms.Count == 0) return 0d;
        var docTerms = Tokenize($"{title} {content}");
        var hits = queryTerms.Count(t => docTerms.Contains(t));
        return (double)hits / queryTerms.Count;
    }
}
