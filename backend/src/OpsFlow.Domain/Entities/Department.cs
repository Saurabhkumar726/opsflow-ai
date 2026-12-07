using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class Department : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Organization Organization { get; set; } = null!;
    public ICollection<Team> Teams { get; set; } = new List<Team>();
}
