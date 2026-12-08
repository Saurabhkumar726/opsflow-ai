using FluentValidation;
using OpsFlow.Application.Features.Workflows.DTOs;

namespace OpsFlow.Application.Features.Workflows.Validators;

public sealed class CreateWorkflowRequestValidator : AbstractValidator<CreateWorkflowRequest>
{
    private static readonly string[] AllowedTriggers = ["TicketCreated", "TicketUpdated", "SlaWarning", "Manual"];
    private static readonly string[] AllowedNodes =
        ["Trigger", "Condition", "Action", "Approval", "Delay", "Notification", "Assignment", "Webhook", "AIAction", "End"];

    public CreateWorkflowRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.TriggerType).NotEmpty().Must(t => AllowedTriggers.Contains(t));
        RuleFor(x => x.Steps).NotEmpty();
        RuleForEach(x => x.Steps).ChildRules(step =>
        {
            step.RuleFor(s => s.StepOrder).GreaterThan(0);
            step.RuleFor(s => s.Name).NotEmpty().MaximumLength(150);
            step.RuleFor(s => s.NodeType).NotEmpty().Must(n => AllowedNodes.Contains(n));
        });
    }
}
