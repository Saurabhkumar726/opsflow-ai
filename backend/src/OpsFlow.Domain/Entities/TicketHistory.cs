using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class TicketHistory : TenantEntity
{
    public Guid TicketId { get; set; }
    public Guid? ActorUserId { get; set; }
    public string EventType { get; set; } = string.Empty; // Created | Assigned | StatusChanged | CommentAdded | AttachmentAdded
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? Notes { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public User? Actor { get; set; }
}
