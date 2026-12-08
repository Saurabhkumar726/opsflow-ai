using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.IntegrationTests.Security;

namespace OpsFlow.IntegrationTests.Tickets;

public sealed class TicketEndpointsTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    private readonly TenantIsolationAndRbacTests.OpsFlowTestFactory _factory;

    public TicketEndpointsTests(TenantIsolationAndRbacTests.OpsFlowTestFactory factory)
    {
        _factory = factory;
    }

    private async Task<(Guid AgentId, string EmpToken, string AgentToken)> SetupAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpsFlowDbContext>();
        await OpsFlowDbContextSeed.SeedAsync(db);
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        var orgId = OpsFlowDbContextSeed.DemoOrganizationId;
        var emp = new User
        {
            OrganizationId = orgId,
            Email = $"tkemp-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Ticket Requester",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        var agent = new User
        {
            OrganizationId = orgId,
            Email = $"tkagent-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Support Agent",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        db.Users.AddRange(emp, agent);
        await db.SaveChangesAsync();

        var (empToken, _) = jwt.GenerateAccessToken(emp, ["Employee"], ["Ticket.Read", "Ticket.Create"]);
        var (agentToken, _) = jwt.GenerateAccessToken(agent, ["IT Support Agent"], ["Ticket.Read", "Ticket.Create", "Ticket.Update", "Ticket.Assign", "Ticket.Resolve"]);

        return (agent.Id, empToken, agentToken);
    }

    [Fact]
    public async Task TicketLifecycle_CreateAssignResolveAndClose_WorksEndToEnd()
    {
        var (agentId, empToken, agentToken) = await SetupAsync();
        var client = _factory.CreateClient();

        // Employee creates an Incident
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);
        var createResp = await client.PostAsJsonAsync("/api/v1/tickets", new
        {
            title = "API Gateway 502 Errors",
            description = "Elevated 502 responses in production EU-West",
            type = "Incident",
            category = "Infrastructure",
            impact = "Enterprise",
            urgency = "Critical",
            affectedService = "OpsFlow API"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var ticketId = created.GetProperty("id").GetGuid();
        Assert.Equal("Critical", created.GetProperty("priority").GetString());
        Assert.Equal("Triaged", created.GetProperty("status").GetString());

        // Employee cannot assign ticket
        var empAssign = await client.PatchAsJsonAsync($"/api/v1/tickets/{ticketId}/assign", new { assignedAgentId = agentId });
        Assert.Equal(HttpStatusCode.Forbidden, empAssign.StatusCode);

        // Agent assigns, moves to In Progress, Resolves, and Closes
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", agentToken);
        var assignResp = await client.PatchAsJsonAsync($"/api/v1/tickets/{ticketId}/assign", new { assignedAgentId = agentId });
        Assert.Equal(HttpStatusCode.OK, assignResp.StatusCode);

        var inProgressResp = await client.PatchAsJsonAsync($"/api/v1/tickets/{ticketId}/status", new { status = "In Progress" });
        Assert.Equal(HttpStatusCode.OK, inProgressResp.StatusCode);

        var resolveResp = await client.PatchAsJsonAsync($"/api/v1/tickets/{ticketId}/status", new { status = "Resolved", resolutionSummary = "Restarted upstream pool" });
        Assert.Equal(HttpStatusCode.OK, resolveResp.StatusCode);

        var closeResp = await client.PatchAsJsonAsync($"/api/v1/tickets/{ticketId}/status", new { status = "Closed" });
        Assert.Equal(HttpStatusCode.OK, closeResp.StatusCode);

        // Verify detail endpoint
        var detailResp = await client.GetAsync($"/api/v1/tickets/{ticketId}");
        Assert.Equal(HttpStatusCode.OK, detailResp.StatusCode);
        var detail = await detailResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Closed", detail.GetProperty("status").GetString());
        Assert.Equal("OpsFlow API", detail.GetProperty("incident").GetProperty("affectedService").GetString());
    }
}
