using FluentValidation;
using ITHelpDesk.ServiceDesk.Api.Dtos;

namespace ITHelpDesk.ServiceDesk.Api.Validators;

public class AddWorklogRequestValidator : AbstractValidator<AddWorklogRequest>
{
    public AddWorklogRequestValidator()
    {
        RuleFor(r => r.UserId)
            .GreaterThan(0);

        RuleFor(r => r.TimeSpentMin)
            .GreaterThanOrEqualTo(0)
            .When(r => r.TimeSpentMin.HasValue);

        RuleFor(r => r.EntryType)
            .MaximumLength(50);
    }
}

