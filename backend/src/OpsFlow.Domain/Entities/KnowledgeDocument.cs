using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public class KnowledgeDocument : TenantEntity
{
    public Guid? KnowledgeArticleId { get; set; }
    public KnowledgeArticle? KnowledgeArticle { get; set; }

    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string? ExtractedText { get; set; }
    public Guid? UploadedByUserId { get; set; }
    public string Status { get; set; } = "Uploaded"; // Uploaded | Indexed | Failed
}
