using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class TicketAttachment : TenantEntity
{
    public Guid TicketId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public string StorageKey { get; set; } = string.Empty;

    public Ticket Ticket { get; set; } = null!;
    public User UploadedBy { get; set; } = null!;
}
