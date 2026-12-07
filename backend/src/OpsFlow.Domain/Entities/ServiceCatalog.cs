using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class ServiceCatalog : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Category { get; set; } = "IT";
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ServiceItem> Items { get; set; } = new List<ServiceItem>();
}
