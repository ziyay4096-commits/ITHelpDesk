using FluentValidation;
using ITHelpDesk.ServiceDesk.Api.Dtos;

namespace ITHelpDesk.ServiceDesk.Api.Validators;

public class CreateAgentCommandRequestValidator : AbstractValidator<CreateAgentCommandRequest>
{
    public CreateAgentCommandRequestValidator()
    {
        RuleFor(r => r.KartId).GreaterThan(0);
        RuleFor(r => r.CommandType).NotEmpty().MaximumLength(100);
        RuleFor(r => r.Payload).NotEmpty();
        RuleFor(r => r.IssuedByUserId).GreaterThan(0);
    }
}

