using FluentValidation;
using ITHelpDesk.ServiceDesk.Api.Dtos;

namespace ITHelpDesk.ServiceDesk.Api.Validators;

public class CreateTicketRequestValidator : AbstractValidator<CreateTicketRequest>
{
    public CreateTicketRequestValidator()
    {
        RuleFor(r => r.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(r => r.Description)
            .MaximumLength(4000);

        RuleFor(r => r.RequesterId)
            .GreaterThan(0);

        RuleFor(r => r.CreatedByUserId)
            .GreaterThan(0)
            .When(r => r.CreatedByUserId.HasValue);

        RuleFor(r => r.Priority)
            .MaximumLength(20);

        RuleFor(r => r.Category)
            .MaximumLength(100);

        RuleFor(r => r.Subcategory)
            .MaximumLength(100);

        RuleFor(r => r.Source)
            .MaximumLength(50);
    }
}

