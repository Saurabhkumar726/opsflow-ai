using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class Team : TenantEntity
{
    public Guid? DepartmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Organization Organization { get; set; } = null!;
    public Department? Department { get; set; }
    public ICollection<TeamMember> Members { get; set; } = new List<TeamMember>();
}
