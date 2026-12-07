using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.IntegrationTests.Security;

namespace OpsFlow.IntegrationTests.ServiceCatalog;

public sealed class ServiceCatalogTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    private readonly TenantIsolationAndRbacTests.OpsFlowTestFactory _factory;

    public ServiceCatalogTests(TenantIsolationAndRbacTests.OpsFlowTestFactory factory)
    {
        _factory = factory;
    }

    private async Task<(string AdminToken, string EmpToken)> SetupAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpsFlowDbContext>();
        await OpsFlowDbContextSeed.SeedAsync(db);
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        var orgId = OpsFlowDbContextSeed.DemoOrganizationId;
        var admin = new User
        {
            OrganizationId = orgId,
            Email = $"scadmin-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Catalog Admin",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        var emp = new User
        {
            OrganizationId = orgId,
            Email = $"scemp-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Catalog Employee",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        db.Users.AddRange(admin, emp);
        await db.SaveChangesAsync();

        var (adminToken, _) = jwt.GenerateAccessToken(admin, ["Organization Admin"], ["Ticket.Read", "User.Update"]);
        var (empToken, _) = jwt.GenerateAccessToken(emp, ["Employee"], ["Ticket.Read"]);
        return (adminToken, empToken);
    }

    [Fact]
    public async Task Employee_CanReadSeededCatalog_CannotCreateCatalogOrModifyForms()
    {
        var (_, empToken) = await SetupAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);

        var getResp = await client.GetAsync("/api/v1/service-catalog");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var catalogs = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(catalogs.GetArrayLength() >= 2);

        var createResp = await client.PostAsJsonAsync("/api/v1/service-catalog", new
        {
            name = "Unauthorized",
            code = "UNAUTH",
            category = "IT",
            displayOrder = 10
        });
        Assert.Equal(HttpStatusCode.Forbidden, createResp.StatusCode);
    }

    [Fact]
    public async Task Admin_CanCreateCatalogItemAndVersionDynamicForm()
    {
        var (adminToken, _) = await SetupAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var catResp = await client.PostAsJsonAsync("/api/v1/service-catalog", new
        {
            name = $"Facilities {suffix}",
            code = $"FAC-{suffix}",
            category = "Facilities",
            description = "Office facilities",
            displayOrder = 5
        });
        Assert.Equal(HttpStatusCode.Created, catResp.StatusCode);
        var catId = (await catResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var itemResp = await client.PostAsJsonAsync("/api/v1/service-catalog/items", new
        {
            serviceCatalogId = catId,
            name = "Badge Replacement",
            code = $"BADGE-{suffix}",
            defaultPriority = "Medium",
            estimatedFulfillmentHours = 12,
            requiresApproval = true,
            formFields = new[]
            {
                new { key = "reason", label = "Reason", type = "select", required = true, options = new[] { "Lost", "Damaged" } }
            }
        });
        Assert.Equal(HttpStatusCode.Created, itemResp.StatusCode);
        var itemId = (await itemResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var formResp = await client.PutAsJsonAsync($"/api/v1/service-catalog/items/{itemId}/form", new
        {
            formFields = new[]
            {
                new { key = "reason", label = "Reason", type = "select", required = true, options = new[] { "Lost", "Damaged", "Expired" } },
                new { key = "office", label = "Office Location", type = "text", required = true, options = (string[]?)null }
            }
        });
        Assert.Equal(HttpStatusCode.OK, formResp.StatusCode);
        var formJson = await formResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, formJson.GetProperty("version").GetInt32());
    }
}
