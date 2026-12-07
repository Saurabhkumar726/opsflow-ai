using OpsFlow.Application.Common.Interfaces;

namespace OpsFlow.Infrastructure.Services;

public sealed class CurrentTenantService : ICurrentTenantService
{
    public Guid? OrganizationId { get; private set; }

    public void SetOrganizationId(Guid organizationId)
    {
        OrganizationId = organizationId;
    }
}
