using OpsFlow.Domain.Common;

namespace OpsFlow.UnitTests.Common;

public sealed class TenantEntityTests
{
    private sealed class SampleTenantEntity : TenantEntity;

    [Fact]
    public void NewTenantEntity_InitializesDefaults()
    {
        var orgId = Guid.NewGuid();
        var entity = new SampleTenantEntity { OrganizationId = orgId };

        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.Equal(orgId, entity.OrganizationId);
        Assert.False(entity.IsDeleted);
        Assert.Null(entity.UpdatedAt);
        Assert.True(entity.CreatedAt <= DateTime.UtcNow);
    }
}
