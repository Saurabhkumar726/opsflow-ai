using OpsFlow.Application.Features.AI.DTOs;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Application.Features.AI.Interfaces;

public interface ITicketIntelligenceService
{
    Task<TicketTriageResult> TriageTicketAsync(
        Ticket ticket,
        CancellationToken cancellationToken = default);

    Task<TicketSummaryResult> SummarizeTicketAsync(
        Ticket ticket,
        IReadOnlyList<TicketComment> comments,
        CancellationToken cancellationToken = default);

    Task<SuggestedReplyResult> SuggestReplyAsync(
        Ticket ticket,
        IReadOnlyList<TicketComment> comments,
        string tone,
        CancellationToken cancellationToken = default);
}
