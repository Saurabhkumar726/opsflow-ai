using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.IntegrationTests.Security;

namespace OpsFlow.IntegrationTests.Tickets;

public sealed class TicketActivityTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    private readonly TenantIsolationAndRbacTests.OpsFlowTestFactory _factory;

    public TicketActivityTests(TenantIsolationAndRbacTests.OpsFlowTestFactory factory)
    {
        _factory = factory;
    }

    private async Task<(string EmpToken, string AgentToken, Guid TicketId)> SetupTicketAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpsFlowDbContext>();
        await OpsFlowDbContextSeed.SeedAsync(db);
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

        var orgId = OpsFlowDbContextSeed.DemoOrganizationId;
        var emp = new User
        {
            OrganizationId = orgId,
            Email = $"actemp-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Activity Employee",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        var agent = new User
        {
            OrganizationId = orgId,
            Email = $"actagent-{Guid.NewGuid():N}@opsflow.test",
            FullName = "Activity Agent",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        var ticket = new Ticket
        {
            OrganizationId = orgId,
            TicketNumber = $"OPS-{Random.Shared.Next(10000, 99999)}",
            Title = "VPN Disconnects",
            Description = "VPN drops every 10 minutes",
            Type = "Ticket",
            Category = "Network",
            Priority = "Medium",
            Status = "New",
            RequesterId = emp.Id
        };

        db.Users.AddRange(emp, agent);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var (empToken, _) = jwt.GenerateAccessToken(emp, ["Employee"], ["Ticket.Read", "Ticket.Create"]);
        var (agentToken, _) = jwt.GenerateAccessToken(agent, ["IT Support Agent"], ["Ticket.Read", "Ticket.Update"]);

        return (empToken, agentToken, ticket.Id);
    }

    [Fact]
    public async Task Comments_InternalNotesHiddenFromEmployee_AndBlockedOnPost()
    {
        var (empToken, agentToken, ticketId) = await SetupTicketAsync();
        var client = _factory.CreateClient();

        // Employee cannot post internal note
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);
        var forbiddenInternal = await client.PostAsJsonAsync($"/api/v1/tickets/{ticketId}/comments", new
        {
            body = "Trying internal note",
            isInternal = true
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenInternal.StatusCode);

        // Employee posts public comment
        var empComment = await client.PostAsJsonAsync($"/api/v1/tickets/{ticketId}/comments", new
        {
            body = "Here are my logs",
            isInternal = false
        });
        Assert.Equal(HttpStatusCode.Created, empComment.StatusCode);

        // Agent posts internal note
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", agentToken);
        var agentInternal = await client.PostAsJsonAsync($"/api/v1/tickets/{ticketId}/comments", new
        {
            body = "Internal triage note",
            isInternal = true
        });
        Assert.Equal(HttpStatusCode.Created, agentInternal.StatusCode);

        // Employee only sees 1 public comment
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);
        var empList = await (await client.GetAsync($"/api/v1/tickets/{ticketId}/comments")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, empList.GetArrayLength());

        // Agent sees both comments
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", agentToken);
        var agentList = await (await client.GetAsync($"/api/v1/tickets/{ticketId}/comments")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, agentList.GetArrayLength());
    }

    [Fact]
    public async Task Attachments_AllowsSafeTxt_RejectsExe_AndRecordsHistory()
    {
        var (empToken, _, ticketId) = await SetupTicketAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);

        // Reject .exe
        using var badForm = new MultipartFormDataContent();
        badForm.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("MZ")), "file", "malware.exe");
        var badResp = await client.PostAsync($"/api/v1/tickets/{ticketId}/attachments", badForm);
        Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);

        // Allow .txt
        using var goodForm = new MultipartFormDataContent();
        var fileBytes = Encoding.UTF8.GetBytes("Diagnostic log line 1");
        var content = new ByteArrayContent(fileBytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        goodForm.Add(content, "file", "diag.txt");

        var goodResp = await client.PostAsync($"/api/v1/tickets/{ticketId}/attachments", goodForm);
        Assert.Equal(HttpStatusCode.Created, goodResp.StatusCode);
        var uploaded = await goodResp.Content.ReadFromJsonAsync<JsonElement>();
        var attachmentId = uploaded.GetProperty("id").GetGuid();

        // Download
        var dlResp = await client.GetAsync($"/api/v1/tickets/{ticketId}/attachments/{attachmentId}/download");
        Assert.Equal(HttpStatusCode.OK, dlResp.StatusCode);
        Assert.Equal("Diagnostic log line 1", await dlResp.Content.ReadAsStringAsync());

        // History contains AttachmentAdded
        var history = await (await client.GetAsync($"/api/v1/tickets/{ticketId}/history")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(history.GetArrayLength() >= 1);
    }
}
