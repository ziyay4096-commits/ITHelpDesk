using FluentValidation;
using ITHelpDesk.ServiceDesk.Api.Dtos;

namespace ITHelpDesk.ServiceDesk.Api.Validators;

public class UpdateTicketRequestValidator : AbstractValidator<UpdateTicketRequest>
{
    public UpdateTicketRequestValidator()
    {
        RuleFor(r => r.UpdatedByUserId)
            .GreaterThan(0);

        RuleFor(r => r.Title)
            .MaximumLength(200);

        RuleFor(r => r.Status)
            .MaximumLength(50);

        RuleFor(r => r.Priority)
            .MaximumLength(20);

        RuleFor(r => r.Category)
            .MaximumLength(100);

        RuleFor(r => r.Subcategory)
            .MaximumLength(100);

        RuleFor(r => r.Tags)
            .MaximumLength(400);
    }
}

