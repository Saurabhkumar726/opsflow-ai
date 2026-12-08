using System.Security.Claims;
using System.Text.Json;

namespace OpsFlow.Application.Features.AI.Interfaces;

public interface IAgentTool
{
    string Name { get; }
    string Description { get; }
    string RequiredPermission { get; }

    Task<string> ExecuteAsync(
        Guid organizationId,
        ClaimsPrincipal user,
        JsonElement arguments,
        CancellationToken cancellationToken = default);
}
