using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;

namespace OpsFlow.IntegrationTests.Security;

public sealed class SecurityAndAuditTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    private readonly TenantIsolationAndRbacTests.OpsFlowTestFactory _factory;

    public SecurityAndAuditTests(TenantIsolationAndRbacTests.OpsFlowTestFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SecurityHeaders_ArePresent_AndAuditLogsEnforceRbac()
    {
        string auditorToken;
        string empToken;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpsFlowDbContext>();
            await OpsFlowDbContextSeed.SeedAsync(db);
            var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

            var auditor = new User
            {
                OrganizationId = OpsFlowDbContextSeed.DemoOrganizationId,
                Email = $"auditor-{Guid.NewGuid():N}@opsflow.test",
                FullName = "Security Auditor",
                PasswordHash = "unused",
                IsEmailVerified = true,
                IsActive = true
            };
            var emp = new User
            {
                OrganizationId = OpsFlowDbContextSeed.DemoOrganizationId,
                Email = $"empsec-{Guid.NewGuid():N}@opsflow.test",
                FullName = "Regular Employee",
                PasswordHash = "unused",
                IsEmailVerified = true,
                IsActive = true
            };
            db.Users.AddRange(auditor, emp);
            await db.SaveChangesAsync();

            (auditorToken, _) = jwt.GenerateAccessToken(auditor, ["Auditor"], ["AuditLog.Read"]);
            (empToken, _) = jwt.GenerateAccessToken(emp, ["Employee"], ["Ticket.Read"]);
        }

        var client = _factory.CreateClient();

        // OWASP security headers on health endpoint
        var healthResp = await client.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);
        Assert.Equal("nosniff", healthResp.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", healthResp.Headers.GetValues("X-Frame-Options").Single());
        Assert.True(healthResp.Headers.Contains("Referrer-Policy"));

        // Employee cannot access audit logs
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empToken);
        var forbiddenResp = await client.GetAsync("/api/v1/audit-logs");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

        // Auditor can inspect audit logs and security summary
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auditorToken);
        var logsResp = await client.GetAsync("/api/v1/audit-logs?page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, logsResp.StatusCode);
        var logsJson = await logsResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(logsJson.TryGetProperty("items", out _));

        var summaryResp = await client.GetAsync("/api/v1/audit-logs/security-summary");
        Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);
        var summaryJson = await summaryResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(summaryJson.GetProperty("securityHeadersEnabled").GetBoolean());
        Assert.True(summaryJson.GetProperty("rateLimitingEnabled").GetBoolean());
    }
}
