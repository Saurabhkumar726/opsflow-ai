using FluentValidation;
using OpsFlow.Application.Features.Knowledge.DTOs;

namespace OpsFlow.Application.Features.Knowledge.Validators;

public sealed class SaveKnowledgeArticleRequestValidator : AbstractValidator<SaveKnowledgeArticleRequest>
{
    public SaveKnowledgeArticleRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Tags).MaximumLength(300);
        RuleFor(x => x.ContentMarkdown).NotEmpty().MaximumLength(50000);
    }
}
