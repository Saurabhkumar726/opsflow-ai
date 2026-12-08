using System.Security.Claims;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.AI.DTOs;
using OpsFlow.Application.Features.AI.Interfaces;
using OpsFlow.Infrastructure.AI;

namespace OpsFlow.UnitTests.AI;

public sealed class AgentOrchestratorTests
{
    private sealed class StubTool : IAgentTool
    {
        public string Name { get; init; } = string.Empty;
        public string Description => "Stub";
        public string RequiredPermission { get; init; } = Permissions.TicketRead;

        public Task<string> ExecuteAsync(Guid organizationId, ClaimsPrincipal user, JsonElement arguments, CancellationToken ct = default)
            => Task.FromResult($"Executed {Name}");
    }

    [Fact]
    public async Task RunAsync_EnforcesToolPermissions_AndExecutesAuthorizedTools()
    {
        var llm = new ConfigurableLlmClient(
            new HttpClient(),
            Options.Create(new AiOptions { Provider = "Heuristic" }),
            NullLogger<ConfigurableLlmClient>.Instance);

        var tools = new IAgentTool[]
        {
            new StubTool { Name = "lookup_ticket", RequiredPermission = Permissions.TicketRead },
            new StubTool { Name = "add_ticket_note", RequiredPermission = Permissions.TicketUpdate },
            new StubTool { Name = "search_knowledge", RequiredPermission = Permissions.KnowledgeRead }
        };

        var orchestrator = new AgentOrchestrator(tools, llm);

        var identity = new ClaimsIdentity(
        [
            new Claim("permission", Permissions.TicketRead),
            new Claim("permission", Permissions.KnowledgeRead)
        ], "Test");
        var user = new ClaimsPrincipal(identity);

        var result = await orchestrator.RunAsync(
            Guid.NewGuid(),
            user,
            new AgentRunRequest("Check ticket and add a note for VPN issue", Guid.NewGuid()));

        Assert.Contains(result.ToolCalls, t => t.ToolName == "lookup_ticket" && t.Succeeded);
        Assert.Contains(result.ToolCalls, t => t.ToolName == "add_ticket_note" && !t.Succeeded && t.ResultSummary.Contains("denied"));
        Assert.Contains(result.ToolCalls, t => t.ToolName == "search_knowledge" && t.Succeeded);
    }
}
