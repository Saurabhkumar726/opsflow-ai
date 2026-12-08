using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public class KnowledgeArticle : TenantEntity
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Category { get; set; } = "General";
    public string? Tags { get; set; }
    public string ContentMarkdown { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft"; // Draft | Published | Archived
    public Guid? AuthorUserId { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public int ViewCount { get; set; }
    public int HelpfulCount { get; set; }

    public ICollection<KnowledgeDocument> Documents { get; set; } = new List<KnowledgeDocument>();
}
