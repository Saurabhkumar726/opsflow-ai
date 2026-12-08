using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.IntegrationTests.Security;

namespace OpsFlow.IntegrationTests.Approvals;

public sealed class ApprovalEndpointsTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    private readonly TenantIsolationAndRbacTests.OpsFlowTestFactory _factory;

    public ApprovalEndpointsTests(TenantIsolationAndRbacTests.OpsFlowTestFactory factory)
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
            Email = $"appadmin-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Approval Admin",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        var emp = new User
        {
            OrganizationId = orgId,
            Email = $"appemp-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Approval Employee",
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
    public async Task ApprovalWorkflow_PausesForApproval_AndResumesWhenApproved()
    {
        var (adminToken, _) = await SetupAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        // Create workflow: Approval (Step 1) -> SetStatus Resolved (Step 2) -> End (Step 3)
        var wfResp = await client.PostAsJsonAsync("/api/v1/workflows", new
        {
            name = $"Approval Gate {Guid.NewGuid():N}"[..24],
            description = "Requires manager approval before resolving",
            triggerType = "Manual",
            steps = new object[]
            {
                new { stepOrder = 1, name = "Manager Approval", nodeType = "Approval", nextStepOrder = 2 },
                new
                {
                    stepOrder = 2,
                    name = "Mark Resolved",
                    nodeType = "Action",
                    nextStepOrder = 3,
                    actions = new[] { new { actionType = "SetStatus", parametersJson = """{"status":"Triaged"}""" } }
                },
                new { stepOrder = 3, name = "End", nodeType = "End" }
            }
        });
        Assert.Equal(HttpStatusCode.Created, wfResp.StatusCode);
        var wfId = (await wfResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var pubResp = await client.PostAsync($"/api/v1/workflows/{wfId}/publish", null);
        Assert.Equal(HttpStatusCode.OK, pubResp.StatusCode);

        var ticketResp = await client.PostAsJsonAsync("/api/v1/tickets", new
        {
            title = "Deploy Hotfix",
            description = "Needs approval",
            type = "ServiceRequest",
            category = "Access",
            priority = "Low"
        });
        Assert.Equal(HttpStatusCode.Created, ticketResp.StatusCode);
        var ticketId = (await ticketResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Execute workflow -> pauses at WaitingApproval and creates ApprovalRequest
        var execResp = await client.PostAsJsonAsync($"/api/v1/workflows/{wfId}/execute", new { ticketId });
        Assert.Equal(HttpStatusCode.OK, execResp.StatusCode);
        var execJson = await execResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("WaitingApproval", execJson.GetProperty("status").GetString());
        var execId = execJson.GetProperty("id").GetGuid();

        var listResp = await client.GetAsync("/api/v1/approvals?status=Pending");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var approvals = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        var targetApproval = approvals.EnumerateArray()
            .First(a => a.TryGetProperty("workflowExecutionId", out var we) && we.ValueKind == JsonValueKind.String && we.GetGuid() == execId);
        var approvalId = targetApproval.GetProperty("id").GetGuid();

        // Approve -> resumes workflow and completes Step 2 (SetStatus Resolved)
        var decideResp = await client.PostAsJsonAsync($"/api/v1/approvals/{approvalId}/decide", new
        {
            decision = "Approved",
            comment = "Approved for release"
        });
        Assert.Equal(HttpStatusCode.OK, decideResp.StatusCode);
        var decideJson = await decideResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Approved", decideJson.GetProperty("status").GetString());
        Assert.Equal("Completed", decideJson.GetProperty("workflowStatus").GetString());

        var ticketDetail = await client.GetFromJsonAsync<JsonElement>($"/api/v1/tickets/{ticketId}");
        Assert.Equal("Triaged", ticketDetail.GetProperty("status").GetString());
    }

    [Fact]
    public async Task StandaloneApproval_CanBeCreatedAndRejected()
    {
        var (adminToken, empToken) = await SetupAsync();
        var client = _factory.CreateClient();

        // Employee cannot list or decide approvals
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);
        var empList = await client.GetAsync("/api/v1/approvals");
        Assert.Equal(HttpStatusCode.Forbidden, empList.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var ticketResp = await client.PostAsJsonAsync("/api/v1/tickets", new
        {
            title = "Hardware Purchase",
            description = "Monitor request",
            type = "ServiceRequest",
            category = "Hardware",
            priority = "Low"
        });
        var ticketId = (await ticketResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var createResp = await client.PostAsJsonAsync("/api/v1/approvals", new
        {
            ticketId,
            title = "Budget Sign-off",
            description = "Finance approval",
            approvalType = "Single",
            requiredApprovals = 1
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var approvalId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var rejectResp = await client.PostAsJsonAsync($"/api/v1/approvals/{approvalId}/decide", new
        {
            decision = "Rejected",
            comment = "Deferred to next quarter"
        });
        Assert.Equal(HttpStatusCode.OK, rejectResp.StatusCode);
        var rejectJson = await rejectResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Rejected", rejectJson.GetProperty("status").GetString());
    }
}
