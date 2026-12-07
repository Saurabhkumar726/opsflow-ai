using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class ServiceRequest : TenantEntity
{
    public Guid TicketId { get; set; }
    public Guid? ServiceItemId { get; set; }
    public string ApprovalStatus { get; set; } = "NotRequired"; // NotRequired | Pending | Approved | Rejected
    public string? FulfillmentNotes { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public ServiceItem? ServiceItem { get; set; }
}
