using OpsFlow.Domain.Entities;

namespace OpsFlow.Application.Features.Sla.Interfaces;

public sealed record SlaEvaluationSummary(
    int EvaluatedCount,
    int WarningsTriggered,
    int EscalatedCount,
    int BreachedCount);

public interface ISlaService
{
    Task AttachSlaAsync(Ticket ticket, CancellationToken cancellationToken = default);
    Task HandleStatusChangeAsync(Ticket ticket, string oldStatus, string newStatus, CancellationToken cancellationToken = default);
    Task<SlaEvaluationSummary> EvaluateActiveSlasAsync(CancellationToken cancellationToken = default);
}
