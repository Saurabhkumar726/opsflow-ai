using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class ServiceItem : TenantEntity
{
    public Guid ServiceCatalogId { get; set; }
    public Guid? OwnerTeamId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DefaultPriority { get; set; } = "Medium";
    public int EstimatedFulfillmentHours { get; set; } = 24;
    public bool RequiresApproval { get; set; }
    public bool IsActive { get; set; } = true;

    public ServiceCatalog ServiceCatalog { get; set; } = null!;
    public Team? OwnerTeam { get; set; }
    public ICollection<DynamicFormDefinition> FormDefinitions { get; set; } = new List<DynamicFormDefinition>();
}
