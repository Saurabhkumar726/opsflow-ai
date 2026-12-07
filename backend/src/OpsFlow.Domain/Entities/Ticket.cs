using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class Ticket : TenantEntity
{
    public string TicketNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = "Ticket"; // Ticket | Incident | ServiceRequest
    public string Category { get; set; } = "General";
    public string? Subcategory { get; set; }
    public string Priority { get; set; } = "Medium"; // Low | Medium | High | Critical
    public string Status { get; set; } = "New"; // New | Triaged | Assigned | In Progress | Pending | Resolved | Closed | Reopened | Cancelled | Escalated

    public Guid RequesterId { get; set; }
    public Guid? AssignedAgentId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? TeamId { get; set; }
    public Guid? ServiceItemId { get; set; }

    public string? FormDataJson { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public User Requester { get; set; } = null!;
    public User? AssignedAgent { get; set; }
    public Department? Department { get; set; }
    public Team? Team { get; set; }
    public ServiceItem? ServiceItem { get; set; }
    public Incident? IncidentDetails { get; set; }
    public ServiceRequest? ServiceRequestDetails { get; set; }
}
