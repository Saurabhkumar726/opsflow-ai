using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class TicketComment : TenantEntity
{
    public Guid TicketId { get; set; }
    public Guid AuthorUserId { get; set; }
    public string Body { get; set; } = string.Empty;
    public bool IsInternal { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public User Author { get; set; } = null!;
}
