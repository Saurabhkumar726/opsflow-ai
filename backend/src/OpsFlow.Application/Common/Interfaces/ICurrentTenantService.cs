namespace OpsFlow.Application.Common.Interfaces;

public interface ICurrentTenantService
{
    Guid? OrganizationId { get; }
    void SetOrganizationId(Guid organizationId);
}
