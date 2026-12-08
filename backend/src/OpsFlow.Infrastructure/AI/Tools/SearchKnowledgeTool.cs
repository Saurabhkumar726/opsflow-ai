using System.Security.Claims;
using System.Text.Json;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.AI.Interfaces;

namespace OpsFlow.Infrastructure.AI.Tools;

public sealed class SearchKnowledgeTool : IAgentTool
{
    private readonly IRagService _rag;

    public SearchKnowledgeTool(IRagService rag)
    {
        _rag = rag;
    }

    public string Name => "search_knowledge";
    public string Description => "Search the organization's knowledge base and uploaded documents for runbooks or troubleshooting steps.";
    public string RequiredPermission => Permissions.KnowledgeRead;

    public async Task<string> ExecuteAsync(
        Guid organizationId,
        ClaimsPrincipal user,
        JsonElement arguments,
        CancellationToken cancellationToken = default)
    {
        var query = arguments.TryGetProperty("query", out var qEl) ? qEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(query))
        {
            return "No search query provided.";
        }

        var result = await _rag.AskAsync(organizationId, query.Trim(), topK: 3, cancellationToken);
        return result.Answer;
    }
}
