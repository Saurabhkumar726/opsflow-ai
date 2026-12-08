using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public class DocumentChunk : TenantEntity
{
    public string SourceType { get; set; } = "Article"; // Article | Document
    public Guid SourceId { get; set; }
    public string SourceTitle { get; set; } = string.Empty;
    public int ChunkIndex { get; set; }
    public string Content { get; set; } = string.Empty;
    public string EmbeddingJson { get; set; } = "[]";
    public int TokenCount { get; set; }
}
