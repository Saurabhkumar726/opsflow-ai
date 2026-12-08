using System.Security.Claims;
using OpsFlow.Application.Features.AI.DTOs;

namespace OpsFlow.Application.Features.AI.Interfaces;

public interface IAgentOrchestrator
{
    IReadOnlyList<AgentToolDescriptor> GetAvailableTools();

    Task<AgentRunResult> RunAsync(
        Guid organizationId,
        ClaimsPrincipal user,
        AgentRunRequest request,
        CancellationToken cancellationToken = default);
}
