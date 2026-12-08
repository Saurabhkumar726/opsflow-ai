using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.IntegrationTests.Security;

namespace OpsFlow.IntegrationTests.Notifications;

public sealed class NotificationEndpointsTests : IClassFixture<TenantIsolationAndRbacTests.OpsFlowTestFactory>
{
    private readonly TenantIsolationAndRbacTests.OpsFlowTestFactory _factory;

    public NotificationEndpointsTests(TenantIsolationAndRbacTests.OpsFlowTestFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task TicketCreation_CreatesNotification_AndUserCanMarkRead()
    {
        string token;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpsFlowDbContext>();
            await OpsFlowDbContextSeed.SeedAsync(db);
            var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();

            var user = new User
            {
                OrganizationId = OpsFlowDbContextSeed.DemoOrganizationId,
                Email = $"notif-{Guid.NewGuid():N}@opsflow.test",
                FullName = "Notif User",
                PasswordHash = "unused",
                IsEmailVerified = true,
                IsActive = true
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            (token, _) = jwt.GenerateAccessToken(user, ["Employee"], ["Ticket.Read", "Ticket.Create"]);
        }

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var ticketResp = await client.PostAsJsonAsync("/api/v1/tickets", new
        {
            title = "VPN Access Issue",
            description = "Cannot connect to VPN",
            type = "Ticket",
            category = "Network",
            priority = "Low"
        });
        Assert.Equal(HttpStatusCode.Created, ticketResp.StatusCode);

        var listResp = await client.GetAsync("/api/v1/notifications");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(listJson.GetProperty("unreadCount").GetInt32() >= 1);
        var firstId = listJson.GetProperty("items")[0].GetProperty("id").GetGuid();

        var readResp = await client.PostAsync($"/api/v1/notifications/{firstId}/read", null);
        Assert.Equal(HttpStatusCode.OK, readResp.StatusCode);
        var readJson = await readResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(readJson.GetProperty("isRead").GetBoolean());

        var readAllResp = await client.PostAsync("/api/v1/notifications/read-all", null);
        Assert.Equal(HttpStatusCode.OK, readAllResp.StatusCode);

        var afterResp = await client.GetFromJsonAsync<JsonElement>("/api/v1/notifications");
        Assert.Equal(0, afterResp.GetProperty("unreadCount").GetInt32());
    }
}
