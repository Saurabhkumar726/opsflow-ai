using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class Incident : TenantEntity
{
    public Guid TicketId { get; set; }
    public string Impact { get; set; } = "Medium";
    public string Urgency { get; set; } = "Medium";
    public string? AffectedService { get; set; }
    public string? RootCause { get; set; }
    public string? ResolutionSummary { get; set; }
    public DateTime DetectedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? MitigatedAtUtc { get; set; }

    public Ticket Ticket { get; set; } = null!;
}
