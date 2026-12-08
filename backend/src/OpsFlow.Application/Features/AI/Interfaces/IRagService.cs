using OpsFlow.Application.Features.AI.DTOs;

namespace OpsFlow.Application.Features.AI.Interfaces;

public interface IRagService
{
    Task<RagReindexResult> ReindexTenantAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<RagAnswerResult> AskAsync(Guid organizationId, string question, int topK = 4, CancellationToken cancellationToken = default);
}
