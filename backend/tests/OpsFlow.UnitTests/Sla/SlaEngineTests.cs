using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.Infrastructure.Services;
using OpsFlow.Infrastructure.Sla;

namespace OpsFlow.UnitTests.Sla;

public sealed class SlaEngineTests
{
    private sealed class FakeClock : IDateTimeProvider
    {
        public DateTime UtcNow { get; set; } = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);
    }

    private static async Task<(SlaService Sla, OpsFlowDbContext Db, FakeClock Clock, Ticket Ticket)> CreateAsync()
    {
        var clock = new FakeClock();
        var options = new DbContextOptionsBuilder<OpsFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new OpsFlowDbContext(options, new CurrentTenantService(), clock);
        await OpsFlowDbContextSeed.SeedAsync(db);

        var requester = new User
        {
            OrganizationId = OpsFlowDbContextSeed.DemoOrganizationId,
            Email = "sla@opsflow.test",
            FullName = "SLA Tester",
            PasswordHash = "unused"
        };
        var ticket = new Ticket
        {
            OrganizationId = OpsFlowDbContextSeed.DemoOrganizationId,
            TicketNumber = "OPS-99999",
            Title = "Critical outage",
            Description = "DB down",
            Type = "Incident",
            Category = "Database",
            Priority = "Critical",
            Status = "New",
            RequesterId = requester.Id
        };

        db.Users.Add(requester);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var slaService = new SlaService(db, clock);
        return (slaService, db, clock, ticket);
    }

    [Fact]
    public async Task EvaluateActiveSlas_Triggers70_85_95_And100BreachProgressively()
    {
        var (slaService, db, clock, ticket) = await CreateAsync();

        await slaService.AttachSlaAsync(ticket);
        await db.SaveChangesAsync();

        // Critical SLA is 60 minutes. Advance 45m (75% consumed)
        clock.UtcNow = clock.UtcNow.AddMinutes(45);
        var res75 = await slaService.EvaluateActiveSlasAsync();
        Assert.Equal(1, res75.WarningsTriggered);
        Assert.Equal(0, res75.EscalatedCount);

        // Advance to 58m total (96.7% consumed) -> triggers 85% warning and 95% escalation
        clock.UtcNow = clock.UtcNow.AddMinutes(13);
        var res96 = await slaService.EvaluateActiveSlasAsync();
        Assert.Equal(1, res96.EscalatedCount);
        Assert.Equal("Escalated", ticket.Status);

        // Advance past 60m -> triggers 100% breach and audit log
        clock.UtcNow = clock.UtcNow.AddMinutes(5);
        var res100 = await slaService.EvaluateActiveSlasAsync();
        Assert.Equal(1, res100.BreachedCount);

        var ticketSla = await db.TicketSLAs.FirstAsync(s => s.TicketId == ticket.Id);
        Assert.True(ticketSla.IsBreached);
    }

    [Fact]
    public async Task HandleStatusChange_PausesOnPendingAndExtendsDeadlineOnResume()
    {
        var (slaService, db, clock, ticket) = await CreateAsync();

        await slaService.AttachSlaAsync(ticket);
        await db.SaveChangesAsync();

        var initialDue = ticket.DueAtUtc!.Value;

        clock.UtcNow = clock.UtcNow.AddMinutes(10);
        await slaService.HandleStatusChangeAsync(ticket, "In Progress", "Pending");
        await db.SaveChangesAsync();

        // Stay Pending for 20 minutes
        clock.UtcNow = clock.UtcNow.AddMinutes(20);
        await slaService.HandleStatusChangeAsync(ticket, "Pending", "In Progress");
        await db.SaveChangesAsync();

        Assert.Equal(initialDue.AddMinutes(20), ticket.DueAtUtc!.Value);
    }
}
