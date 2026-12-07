using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class TeamMember : TenantEntity
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
    public bool IsLead { get; set; }

    public Team Team { get; set; } = null!;
    public User User { get; set; } = null!;
}
