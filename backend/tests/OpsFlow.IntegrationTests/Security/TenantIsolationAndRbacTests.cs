using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;

namespace OpsFlow.IntegrationTests.Security;

public sealed class TenantIsolationAndRbacTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    public sealed class OpsFlowTestFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"OpsFlowTest_{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Issuer"] = "OpsFlow.API",
                    ["Jwt:Audience"] = "OpsFlow.Web",
                    ["Jwt:SigningKey"] = "Integration-Test-Signing-Key-At-Least-32-Chars!",
                    ["Jwt:AccessTokenMinutes"] = "15",
                    ["Jwt:RefreshTokenDays"] = "7"
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<OpsFlowDbContext>>();
                services.RemoveAll<DbContextOptions<OpsFlowDbContext>>();

                services.AddDbContext<OpsFlowDbContext>(options =>
                    options.UseInMemoryDatabase(_dbName));
            });
        }
    }

    private readonly OpsFlowTestFactory _factory;

    public TenantIsolationAndRbacTests(OpsFlowTestFactory factory)
    {
        _factory = factory;
    }

    private async Task<(Guid OrgAId, Guid OrgBId, Guid OrgBUserId, string OrgAAdminToken, string OrgAEmployeeToken, Guid SuperAdminRoleId)> SeedAndCreateTokensAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpsFlowDbContext>();
        await OpsFlowDbContextSeed.SeedAsync(db);

        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        var orgAId = OpsFlowDbContextSeed.DemoOrganizationId;
        var orgBId = Guid.NewGuid();
        if (!await db.Organizations.IgnoreQueryFilters().AnyAsync(o => o.Id == orgBId))
        {
            db.Organizations.Add(new Organization
            {
                Id = orgBId,
                Name = "Tenant B Corp",
                Slug = $"tenant-b-{orgBId:N}"[..20],
                IsActive = true
            });
        }

        var orgAAdmin = new User
        {
            OrganizationId = orgAId,
            Email = $"admin-{Guid.NewGuid():N}@orga.test",
            FullName = "Org A Admin",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };

        var orgAEmployee = new User
        {
            OrganizationId = orgAId,
            Email = $"emp-{Guid.NewGuid():N}@orga.test",
            FullName = "Org A Employee",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };

        var orgBUser = new User
        {
            OrganizationId = orgBId,
            Email = $"user-{Guid.NewGuid():N}@orgb.test",
            FullName = "Org B User",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };

        db.Users.AddRange(orgAAdmin, orgAEmployee, orgBUser);
        await db.SaveChangesAsync();

        var superAdminRole = await db.Roles.IgnoreQueryFilters()
            .FirstAsync(r => r.Name == "Super Admin" && r.OrganizationId == null);

        var (adminToken, _) = jwt.GenerateAccessToken(
            orgAAdmin,
            ["Organization Admin"],
            ["User.Read", "User.Update"]);

        var (empToken, _) = jwt.GenerateAccessToken(
            orgAEmployee,
            ["Employee"],
            ["Ticket.Read", "Ticket.Create"]);

        return (orgAId, orgBId, orgBUser.Id, adminToken, empToken, superAdminRole.Id);
    }

    [Fact]
    public async Task UnauthenticatedRequest_ToProtectedUsersEndpoint_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/users");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task EmployeeWithoutUserReadPermission_Gets403OnUsersAndRoles()
    {
        var (_, _, _, _, empToken, _) = await SeedAndCreateTokensAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);

        var usersResp = await client.GetAsync("/api/v1/users");
        var rolesResp = await client.GetAsync("/api/v1/roles");

        Assert.Equal(HttpStatusCode.Forbidden, usersResp.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, rolesResp.StatusCode);
    }

    [Fact]
    public async Task OrgAAdmin_CannotSeeOrFetchOrgBUsers_IdorBlocked()
    {
        var (orgAId, _, orgBUserId, adminToken, _, _) = await SeedAndCreateTokensAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var listResp = await client.GetAsync("/api/v1/users");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);

        var listJson = await listResp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(listJson);
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            Assert.Equal(orgAId, item.GetProperty("organizationId").GetGuid());
        }

        // IDOR attempt: Org A admin requesting Org B user by ID must get 404 Not Found
        var idorResp = await client.GetAsync($"/api/v1/users/{orgBUserId}");
        Assert.Equal(HttpStatusCode.NotFound, idorResp.StatusCode);
    }

    [Fact]
    public async Task SpoofedOrganizationHeader_Returns403TenantMismatch()
    {
        var (_, orgBId, _, adminToken, _, _) = await SeedAndCreateTokensAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        client.DefaultRequestHeaders.Add("X-Organization-Id", orgBId.ToString());

        var resp = await client.GetAsync("/api/v1/users");
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task OrgAdmin_CannotEscalateToSuperAdmin_Returns403()
    {
        var (_, _, _, adminToken, _, superAdminRoleId) = await SeedAndCreateTokensAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var usersResp = await client.GetAsync("/api/v1/users");
        var users = await usersResp.Content.ReadFromJsonAsync<JsonElement>();
        var targetUserId = users[0].GetProperty("id").GetGuid();

        var escalateResp = await client.PostAsJsonAsync(
            $"/api/v1/users/{targetUserId}/roles",
            new { roleId = superAdminRoleId });

        Assert.Equal(HttpStatusCode.Forbidden, escalateResp.StatusCode);
    }
}
