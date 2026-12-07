using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.IntegrationTests.Security;

namespace OpsFlow.IntegrationTests.Organizations;

public sealed class OrganizationAndAdminTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    private readonly TenantIsolationAndRbacTests.OpsFlowTestFactory _factory;

    public OrganizationAndAdminTests(TenantIsolationAndRbacTests.OpsFlowTestFactory factory)
    {
        _factory = factory;
    }

    private async Task<(string AdminToken, string EmployeeToken, Guid EmployeeRoleId)> SetupAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpsFlowDbContext>();
        await OpsFlowDbContextSeed.SeedAsync(db);
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        var orgId = OpsFlowDbContextSeed.DemoOrganizationId;
        var admin = new User
        {
            OrganizationId = orgId,
            Email = $"orgadmin-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Admin User",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        var emp = new User
        {
            OrganizationId = orgId,
            Email = $"emp-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Employee User",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        db.Users.AddRange(admin, emp);
        await db.SaveChangesAsync();

        var empRole = db.Roles.IgnoreQueryFilters().First(r => r.Name == "Employee" && r.OrganizationId == null);

        var (adminToken, _) = jwt.GenerateAccessToken(admin, ["Organization Admin"], ["User.Read", "User.Create", "User.Update"]);
        var (empToken, _) = jwt.GenerateAccessToken(emp, ["Employee"], ["Ticket.Read", "Ticket.Create"]);

        return (adminToken, empToken, empRole.Id);
    }

    [Fact]
    public async Task OrganizationSettings_GetAndUpdate_WorksForAdminAndBlocksEmployee()
    {
        var (adminToken, empToken, _) = await SetupAsync();
        var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);
        var empGet = await client.GetAsync("/api/v1/organization");
        Assert.Equal(HttpStatusCode.OK, empGet.StatusCode);

        var empPut = await client.PutAsJsonAsync("/api/v1/organization", new
        {
            name = "Hacked Org",
            timeZone = "UTC",
            currency = "USD",
            language = "en-US"
        });
        Assert.Equal(HttpStatusCode.Forbidden, empPut.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var adminPut = await client.PutAsJsonAsync("/api/v1/organization", new
        {
            name = "OpsFlow Demo Enterprise",
            timeZone = "Asia/Kolkata",
            currency = "USD",
            language = "en-US"
        });
        Assert.Equal(HttpStatusCode.OK, adminPut.StatusCode);
    }

    [Fact]
    public async Task DepartmentsTeamsAndUserInvite_EndToEndFlow_Succeeds()
    {
        var (adminToken, _, employeeRoleId) = await SetupAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var deptCode = $"OPS{Guid.NewGuid():N}"[..8].ToUpperInvariant();
        var deptResp = await client.PostAsJsonAsync("/api/v1/departments", new
        {
            name = "Cloud Operations",
            code = deptCode,
            description = "Azure & infra"
        });
        Assert.Equal(HttpStatusCode.Created, deptResp.StatusCode);
        var deptJson = await deptResp.Content.ReadFromJsonAsync<JsonElement>();
        var deptId = deptJson.GetProperty("id").GetGuid();

        var teamResp = await client.PostAsJsonAsync("/api/v1/teams", new
        {
            departmentId = deptId,
            name = $"SRE Team {deptCode}",
            description = "Reliability"
        });
        Assert.Equal(HttpStatusCode.Created, teamResp.StatusCode);
        var teamJson = await teamResp.Content.ReadFromJsonAsync<JsonElement>();
        var teamId = teamJson.GetProperty("id").GetGuid();

        var inviteResp = await client.PostAsJsonAsync("/api/v1/users/invite", new
        {
            fullName = "Invited Engineer",
            email = $"invited-{deptCode.ToLowerInvariant()}@opsflow.test",
            roleId = employeeRoleId,
            temporaryPassword = "TempPassword!1"
        });
        Assert.Equal(HttpStatusCode.Created, inviteResp.StatusCode);
        var userJson = await inviteResp.Content.ReadFromJsonAsync<JsonElement>();
        var userId = userJson.GetProperty("id").GetGuid();

        var addMemberResp = await client.PostAsJsonAsync($"/api/v1/teams/{teamId}/members", new
        {
            userId,
            isLead = true
        });
        Assert.Equal(HttpStatusCode.OK, addMemberResp.StatusCode);

        var disableResp = await client.PatchAsJsonAsync($"/api/v1/users/{userId}/status", new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, disableResp.StatusCode);
    }

    [Fact]
    public async Task Profile_SelfServiceReadAndUpdate_WorksForEmployee()
    {
        var (_, empToken, _) = await SetupAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);

        var getResp = await client.GetAsync("/api/v1/profile");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var putResp = await client.PutAsJsonAsync("/api/v1/profile", new { fullName = "Updated Employee Name" });
        Assert.Equal(HttpStatusCode.OK, putResp.StatusCode);
        var json = await putResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Updated Employee Name", json.GetProperty("fullName").GetString());
    }
}
