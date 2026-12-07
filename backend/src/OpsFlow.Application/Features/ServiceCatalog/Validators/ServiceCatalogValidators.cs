using FluentValidation;
using OpsFlow.Application.Features.ServiceCatalog.DTOs;

namespace OpsFlow.Application.Features.ServiceCatalog.Validators;

public sealed class FormFieldDtoValidator : AbstractValidator<FormFieldDto>
{
    private static readonly string[] AllowedTypes = ["text", "textarea", "select", "number", "checkbox", "date"];

    public FormFieldDtoValidator()
    {
        RuleFor(x => x.Key).NotEmpty().MaximumLength(60).Matches("^[a-zA-Z][a-zA-Z0-9_]*$");
        RuleFor(x => x.Label).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Type).NotEmpty().Must(t => AllowedTypes.Contains(t))
            .WithMessage("Field type must be one of: text, textarea, select, number, checkbox, date.");
    }
}

public sealed class CreateServiceCatalogRequestValidator : AbstractValidator<CreateServiceCatalogRequest>
{
    public CreateServiceCatalogRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class CreateServiceItemRequestValidator : AbstractValidator<CreateServiceItemRequest>
{
    private static readonly string[] AllowedPriorities = ["Low", "Medium", "High", "Critical"];

    public CreateServiceItemRequestValidator()
    {
        RuleFor(x => x.ServiceCatalogId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(60);
        RuleFor(x => x.DefaultPriority).NotEmpty().Must(p => AllowedPriorities.Contains(p));
        RuleFor(x => x.EstimatedFulfillmentHours).InclusiveBetween(1, 720);
        RuleForEach(x => x.FormFields).SetValidator(new FormFieldDtoValidator()).When(x => x.FormFields is not null);
    }
}

public sealed class UpdateDynamicFormRequestValidator : AbstractValidator<UpdateDynamicFormRequest>
{
    public UpdateDynamicFormRequestValidator()
    {
        RuleFor(x => x.FormFields).NotNull();
        RuleForEach(x => x.FormFields).SetValidator(new FormFieldDtoValidator());
    }
}
