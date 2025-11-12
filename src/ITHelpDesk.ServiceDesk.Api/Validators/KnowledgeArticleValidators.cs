using FluentValidation;
using ITHelpDesk.ServiceDesk.Api.Dtos;

namespace ITHelpDesk.ServiceDesk.Api.Validators;

public class CreateKnowledgeArticleRequestValidator : AbstractValidator<CreateKnowledgeArticleRequest>
{
    public CreateKnowledgeArticleRequestValidator()
    {
        RuleFor(r => r.Title).NotEmpty().MaximumLength(200);
        RuleFor(r => r.Content).NotEmpty();
        RuleFor(r => r.Summary).MaximumLength(500);
        RuleFor(r => r.Category).MaximumLength(100);
        RuleFor(r => r.Tags).MaximumLength(400);
        RuleFor(r => r.CreatedByUserId).GreaterThan(0);
    }
}

public class UpdateKnowledgeArticleRequestValidator : AbstractValidator<UpdateKnowledgeArticleRequest>
{
    public UpdateKnowledgeArticleRequestValidator()
    {
        Include(new CreateKnowledgeArticleRequestValidator());
        RuleFor(r => r.UpdatedByUserId).GreaterThan(0);
    }
}

public class KnowledgeArticleApprovalRequestValidator : AbstractValidator<KnowledgeArticleApprovalRequest>
{
    public KnowledgeArticleApprovalRequestValidator()
    {
        RuleFor(r => r.UserId).GreaterThan(0);
        RuleFor(r => r.Notes).MaximumLength(1000);
    }
}

public class AddArticleFeedbackRequestValidator : AbstractValidator<AddArticleFeedbackRequest>
{
    public AddArticleFeedbackRequestValidator()
    {
        RuleFor(r => r.Rating)
            .InclusiveBetween((byte)1, (byte)5)
            .When(r => r.Rating.HasValue);

        RuleFor(r => r.Comment)
            .MaximumLength(1000);
    }
}

