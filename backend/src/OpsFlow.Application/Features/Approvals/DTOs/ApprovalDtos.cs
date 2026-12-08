namespace OpsFlow.Application.Features.Approvals.DTOs;

public sealed record CreateApprovalRequest(
    Guid TicketId,
    string Title,
    string? Description,
    string ApprovalType = "Single",
    int RequiredApprovals = 1,
    IReadOnlyList<Guid>? ApproverUserIds = null);

public sealed record DecideApprovalRequest(
    string Decision,
    string? Comment);
