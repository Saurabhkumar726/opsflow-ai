using FluentValidation;
using OpsFlow.Application.Features.Tickets.DTOs;

namespace OpsFlow.Application.Features.Tickets.Validators;

public sealed class CreateTicketRequestValidator : AbstractValidator<CreateTicketRequest>
{
    private static readonly string[] AllowedTypes = ["Ticket", "Incident", "ServiceRequest"];
    private static readonly string[] AllowedPriorities = ["Low", "Medium", "High", "Critical"];

    public CreateTicketRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MinimumLength(3).MaximumLength(250);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Type).NotEmpty().Must(t => AllowedTypes.Contains(t))
            .WithMessage("Type must be Ticket, Incident, or ServiceRequest.");
        RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Subcategory).MaximumLength(80);
        RuleFor(x => x.Priority).Must(p => p is null || AllowedPriorities.Contains(p))
            .WithMessage("Priority must be Low, Medium, High, or Critical.");
    }
}

public sealed class UpdateTicketStatusRequestValidator : AbstractValidator<UpdateTicketStatusRequest>
{
    private static readonly string[] AllowedStatuses =
        ["New", "Triaged", "Assigned", "In Progress", "Pending", "Resolved", "Closed", "Reopened", "Cancelled", "Escalated"];

    public UpdateTicketStatusRequestValidator()
    {
        RuleFor(x => x.Status).NotEmpty().Must(s => AllowedStatuses.Contains(s));
        RuleFor(x => x.ResolutionSummary).MaximumLength(2000);
    }
}
