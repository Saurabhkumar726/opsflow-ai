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

namespace OpsFlow.IntegrationTests.Knowledge;

public sealed class KnowledgeEndpointsTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    private readonly TenantIsolationAndRbacTests.OpsFlowTestFactory _factory;

    public KnowledgeEndpointsTests(TenantIsolationAndRbacTests.OpsFlowTestFactory factory)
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
            Email = $"kbadmin-{Guid.NewGuid():N}@opsflow.test",
            FullName = "KB Admin",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        var emp = new User
        {
            OrganizationId = orgId,
            Email = $"kbemp-{Guid.NewGuid():N}@opsflow.test",
            FullName = "KB Employee",
            PasswordHash = "unused",
            IsEmailVerified = true,
            IsActive = true
        };
        db.Users.AddRange(admin, emp);
        await db.SaveChangesAsync();

        var (adminToken, _) = jwt.GenerateAccessToken(admin, ["Organization Admin"], ["Knowledge.Read", "Knowledge.Manage"]);
        var (empToken, _) = jwt.GenerateAccessToken(emp, ["Employee"], ["Knowledge.Read"]);
        return (adminToken, empToken);
    }

    [Fact]
    public async Task KnowledgeBase_SearchVoteCreatePublishAndDocumentUpload_WorksWithRbac()
    {
        var (adminToken, empToken) = await SetupAsync();
        var client = _factory.CreateClient();

        // Employee can search seeded articles and vote helpful, but cannot create
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);
        var searchResp = await client.GetAsync("/api/v1/knowledge/articles?q=VPN");
        Assert.Equal(HttpStatusCode.OK, searchResp.StatusCode);
        var articles = await searchResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(articles.GetArrayLength() >= 1);
        var firstId = articles[0].GetProperty("id").GetGuid();

        var helpfulResp = await client.PostAsync($"/api/v1/knowledge/articles/{firstId}/helpful", null);
        Assert.Equal(HttpStatusCode.OK, helpfulResp.StatusCode);

        var forbiddenCreate = await client.PostAsJsonAsync("/api/v1/knowledge/articles", new
        {
            title = "Unauthorized Article",
            category = "General",
            contentMarkdown = "Should fail"
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

        // Admin creates and publishes an article, then uploads & downloads a markdown document
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var createResp = await client.PostAsJsonAsync("/api/v1/knowledge/articles", new
        {
            title = "Database Failover SOP",
            category = "Operations",
            tags = "sql,failover",
            contentMarkdown = "# Failover\nRun health check first.",
            publish = false
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var articleId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var pubResp = await client.PostAsync($"/api/v1/knowledge/articles/{articleId}/publish", null);
        Assert.Equal(HttpStatusCode.OK, pubResp.StatusCode);

        using var form = new MultipartFormDataContent();
        var fileBytes = Encoding.UTF8.GetBytes("# Runbook\nVerify replica lag.");
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/markdown");
        form.Add(fileContent, "file", "failover-runbook.md");

        var uploadResp = await client.PostAsync($"/api/v1/knowledge/documents?articleId={articleId}", form);
        Assert.Equal(HttpStatusCode.Created, uploadResp.StatusCode);
        var docJson = await uploadResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Indexed", docJson.GetProperty("status").GetString());
        var docId = docJson.GetProperty("id").GetGuid();

        var downloadResp = await client.GetAsync($"/api/v1/knowledge/documents/{docId}/download");
        Assert.Equal(HttpStatusCode.OK, downloadResp.StatusCode);
        var downloadedText = await downloadResp.Content.ReadAsStringAsync();
        Assert.Contains("Verify replica lag", downloadedText);
    }
}
