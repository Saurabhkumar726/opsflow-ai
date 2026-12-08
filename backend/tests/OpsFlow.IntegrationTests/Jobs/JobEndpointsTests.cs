using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.IntegrationTests.Security;

namespace OpsFlow.IntegrationTests.Jobs;

public sealed class JobEndpointsTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    private readonly TenantIsolationAndRbacTests.OpsFlowTestFactory _factory;

    public JobEndpointsTests(TenantIsolationAndRbacTests.OpsFlowTestFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Admin_CanInspectRecurringJobsAndTriggerSlaJob_WhileEmployeeIsForbidden()
    {
        string adminToken;
        string empToken;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpsFlowDbContext>();
            await OpsFlowDbContextSeed.SeedAsync(db);
            var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

            var admin = new User
            {
                OrganizationId = OpsFlowDbContextSeed.DemoOrganizationId,
                Email = $"jobadmin-{Guid.NewGuid():N}@opsflow.test",
                FullName = "Job Admin",
                PasswordHash = "unused",
                IsEmailVerified = true,
                IsActive = true
            };
            var emp = new User
            {
                OrganizationId = OpsFlowDbContextSeed.DemoOrganizationId,
                Email = $"jobemp-{Guid.NewGuid():N}@opsflow.test",
                FullName = "Job Employee",
                PasswordHash = "unused",
                IsEmailVerified = true,
                IsActive = true
            };
            db.Users.AddRange(admin, emp);
            await db.SaveChangesAsync();

            (adminToken, _) = jwt.GenerateAccessToken(admin, ["Organization Admin"], ["Workflow.Read", "Workflow.Manage"]);
            (empToken, _) = jwt.GenerateAccessToken(emp, ["Employee"], ["Ticket.Read"]);
        }

        var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);
        var forbiddenResp = await client.GetAsync("/api/v1/jobs/recurring");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var listResp = await client.GetAsync("/api/v1/jobs/recurring");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("InMemory", listJson.GetProperty("storageMode").GetString());

        var triggerResp = await client.PostAsync("/api/v1/jobs/sla-evaluation/trigger", null);
        Assert.Equal(HttpStatusCode.Accepted, triggerResp.StatusCode);
        var triggerJson = await triggerResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(triggerJson.GetProperty("jobId").GetString()));
        Assert.Equal("Enqueued", triggerJson.GetProperty("status").GetString());
    }
}
