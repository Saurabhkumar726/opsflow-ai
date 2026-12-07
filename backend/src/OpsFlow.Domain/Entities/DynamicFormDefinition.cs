using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class DynamicFormDefinition : TenantEntity
{
    public Guid ServiceItemId { get; set; }
    public int Version { get; set; } = 1;
    public string SchemaJson { get; set; } = "[]";
    public bool IsActive { get; set; } = true;

    public ServiceItem ServiceItem { get; set; } = null!;
}
