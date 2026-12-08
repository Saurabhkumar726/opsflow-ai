using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.IntegrationTests.Security;

namespace OpsFlow.IntegrationTests.Workflows;

public sealed class WorkflowEndpointsTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    private readonly TenantIsolationAndRbacTests.OpsFlowTestFactory _factory;

    public WorkflowEndpointsTests(TenantIsolationAndRbacTests.OpsFlowTestFactory factory)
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
            Email = $"wfadmin-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Workflow Admin",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        var emp = new User
        {
            OrganizationId = orgId,
            Email = $"wfemp-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Workflow Employee",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        db.Users.AddRange(admin, emp);
        await db.SaveChangesAsync();

        var (adminToken, _) = jwt.GenerateAccessToken(admin, ["Organization Admin"], ["Workflow.Read", "Workflow.Manage", "Ticket.Create", "Ticket.Read"]);
        var (empToken, _) = jwt.GenerateAccessToken(emp, ["Employee"], ["Ticket.Read", "Ticket.Create"]);
        return (adminToken, empToken);
    }

    [Fact]
    public async Task SeededWorkflow_AutoRoutesHighPriorityTicket_AndLogsExecution()
    {
        var (adminToken, empToken) = await SetupAsync();
        var client = _factory.CreateClient();

        // Employee cannot read/manage workflows
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);
        var empWfResp = await client.GetAsync("/api/v1/workflows");
        Assert.Equal(HttpStatusCode.Forbidden, empWfResp.StatusCode);

        // Employee creates High priority ticket -> seeded workflow triggers automatically
        var ticketResp = await client.PostAsJsonAsync("/api/v1/tickets", new
        {
            title = "Production Auth Latency",
            description = "Slow token validation",
            type = "Ticket",
            category = "Performance",
            priority = "High"
        });
        Assert.Equal(HttpStatusCode.Created, ticketResp.StatusCode);
        var created = await ticketResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Triaged", created.GetProperty("status").GetString());

        // Admin verifies execution history
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var execsResp = await client.GetAsync("/api/v1/workflows/executions");
        Assert.Equal(HttpStatusCode.OK, execsResp.StatusCode);
        var execs = await execsResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(execs.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task Admin_CanCreatePublishAndExecuteCustomWorkflow()
    {
        var (adminToken, _) = await SetupAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var wfResp = await client.PostAsJsonAsync("/api/v1/workflows", new
        {
            name = $"Security Auto-Note {Guid.NewGuid():N}"[..24],
            description = "Adds triage note",
            triggerType = "Manual",
            steps = new object[]
            {
                new
                {
                    stepOrder = 1,
                    name = "Add Note",
                    nodeType = "Action",
                    nextStepOrder = 2,
                    actions = new[]
                    {
                        new { actionType = "AddNote", parametersJson = """{"body":"Automated security check queued."}""" }
                    }
                },
                new
                {
                    stepOrder = 2,
                    name = "End",
                    nodeType = "End"
                }
            }
        });
        Assert.Equal(HttpStatusCode.Created, wfResp.StatusCode);
        var wfId = (await wfResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var pubResp = await client.PostAsync($"/api/v1/workflows/{wfId}/publish", null);
        Assert.Equal(HttpStatusCode.OK, pubResp.StatusCode);

        var ticketResp = await client.PostAsJsonAsync("/api/v1/tickets", new
        {
            title = "Manual WF Target",
            description = "Testing manual execution",
            type = "Ticket",
            category = "Security",
            priority = "Low"
        });
        var ticketId = (await ticketResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var execResp = await client.PostAsJsonAsync($"/api/v1/workflows/{wfId}/execute", new { ticketId });
        Assert.Equal(HttpStatusCode.OK, execResp.StatusCode);
        var execJson = await execResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Completed", execJson.GetProperty("status").GetString());

        // Update workflow via visual builder PUT endpoint
        var updateResp = await client.PutAsJsonAsync($"/api/v1/workflows/{wfId}", new
        {
            name = "Updated Visual Workflow",
            description = "Updated from canvas",
            triggerType = "TicketCreated",
            definitionJson = """{"nodes":[{"id":"1","type":"workflowNode"}],"edges":[]}""",
            steps = new object[]
            {
                new { stepOrder = 1, name = "Start", nodeType = "Trigger", nextStepOrder = 2 },
                new { stepOrder = 2, name = "End", nodeType = "End" }
            }
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updatedJson = await updateResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Updated Visual Workflow", updatedJson.GetProperty("name").GetString());
    }
}
