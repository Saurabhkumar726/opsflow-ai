using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.IntegrationTests.Security;

namespace OpsFlow.IntegrationTests.Analytics;

public sealed class AnalyticsEndpointsTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    private readonly TenantIsolationAndRbacTests.OpsFlowTestFactory _factory;

    public AnalyticsEndpointsTests(TenantIsolationAndRbacTests.OpsFlowTestFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task AnalyticsOverviewAndCsvExport_RespectRbacAndReturnMetrics()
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
                Email = $"repadmin-{Guid.NewGuid():N}@opsflow.test",
                FullName = "Report Admin",
                PasswordHash = "unused",
                IsEmailVerified = true,
                IsActive = true
            };
            var emp = new User
            {
                OrganizationId = OpsFlowDbContextSeed.DemoOrganizationId,
                Email = $"repemp-{Guid.NewGuid():N}@opsflow.test",
                FullName = "Report Employee",
                PasswordHash = "unused",
                IsEmailVerified = true,
                IsActive = true
            };
            db.Users.AddRange(admin, emp);
            await db.SaveChangesAsync();

            (adminToken, _) = jwt.GenerateAccessToken(admin, ["Organization Admin"], ["Report.Read", "Ticket.Create", "Ticket.Read"]);
            (empToken, _) = jwt.GenerateAccessToken(emp, ["Employee"], ["Ticket.Read"]);
        }

        var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);
        var forbiddenResp = await client.GetAsync("/api/v1/analytics/overview");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        await client.PostAsJsonAsync("/api/v1/tickets", new
        {
            title = "Analytics Sample Ticket",
            description = "Verify reporting metrics",
            type = "Ticket",
            category = "General",
            priority = "Low"
        });

        var overviewResp = await client.GetAsync("/api/v1/analytics/overview");
        Assert.Equal(HttpStatusCode.OK, overviewResp.StatusCode);
        var overviewJson = await overviewResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(overviewJson.GetProperty("tickets").GetProperty("total").GetInt32() >= 1);
        Assert.True(overviewJson.GetProperty("sla").GetProperty("complianceRatePercent").GetDouble() >= 0);

        var csvResp = await client.GetAsync("/api/v1/analytics/tickets/export");
        Assert.Equal(HttpStatusCode.OK, csvResp.StatusCode);
        Assert.Equal("text/csv", csvResp.Content.Headers.ContentType?.MediaType);
        var csvBody = await csvResp.Content.ReadAsStringAsync();
        Assert.Contains("TicketNumber,Title,Type,Category,Priority,Status,CreatedAtUtc", csvBody);
    }
}
