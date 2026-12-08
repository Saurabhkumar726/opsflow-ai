using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.AI;

namespace OpsFlow.UnitTests.AI;

public sealed class TicketIntelligenceServiceTests
{
    [Fact]
    public async Task HeuristicIntelligence_TriagesSummarizesAndDraftsReply()
    {
        var client = new ConfigurableLlmClient(
            new HttpClient(),
            Options.Create(new AiOptions { Provider = "Heuristic" }),
            NullLogger<ConfigurableLlmClient>.Instance);
        var service = new TicketIntelligenceService(client);

        var ticket = new Ticket
        {
            TicketNumber = "TKT-9001",
            Title = "Production VPN gateway outage",
            Description = "Users are blocked from connecting to VPN in production.",
            Type = "Incident",
            Category = "General",
            Priority = "Medium",
            Status = "New"
        };

        var triage = await service.TriageTicketAsync(ticket);
        Assert.Equal("Network", triage.SuggestedCategory);
        Assert.Equal("Critical", triage.SuggestedPriority);
        Assert.Equal("Platform Engineering", triage.SuggestedTeam);

        var summary = await service.SummarizeTicketAsync(ticket, []);
        Assert.False(string.IsNullOrWhiteSpace(summary.Summary));
        Assert.NotEmpty(summary.KeyPoints);

        var reply = await service.SuggestReplyAsync(ticket, [], "Empathetic");
        Assert.Equal("Empathetic", reply.Tone);
        Assert.False(string.IsNullOrWhiteSpace(reply.DraftReply));
    }
}
