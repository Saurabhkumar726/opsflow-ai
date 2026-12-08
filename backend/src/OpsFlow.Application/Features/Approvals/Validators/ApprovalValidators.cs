using FluentValidation;
using OpsFlow.Application.Features.Approvals.DTOs;

namespace OpsFlow.Application.Features.Approvals.Validators;

public sealed class CreateApprovalRequestValidator : AbstractValidator<CreateApprovalRequest>
{
    private static readonly string[] AllowedTypes = ["Single", "Sequential", "Parallel"];

    public CreateApprovalRequestValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.ApprovalType).NotEmpty().Must(t => AllowedTypes.Contains(t));
        RuleFor(x => x.RequiredApprovals).GreaterThan(0);
    }
}

public sealed class DecideApprovalRequestValidator : AbstractValidator<DecideApprovalRequest>
{
    private static readonly string[] AllowedDecisions = ["Approved", "Rejected"];

    public DecideApprovalRequestValidator()
    {
        RuleFor(x => x.Decision).NotEmpty().Must(d => AllowedDecisions.Contains(d));
        RuleFor(x => x.Comment).MaximumLength(1000);
    }
}
