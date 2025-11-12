using FluentValidation;
using ITHelpDesk.AgentTelemetry.Api.Dtos;

namespace ITHelpDesk.AgentTelemetry.Api.Validators;

public class CommandLeaseRequestValidator : AbstractValidator<CommandLeaseRequest>
{
    public CommandLeaseRequestValidator()
    {
        RuleFor(r => r.KartId).GreaterThan(0);
        RuleFor(r => r.MaxCommands).InclusiveBetween(1, 20);
    }
}

public class CommandResultRequestValidator : AbstractValidator<CommandResultRequest>
{
    public CommandResultRequestValidator()
    {
        RuleFor(r => r.AgentCommandId).GreaterThan(0);
        RuleFor(r => r.LeaseToken).NotEmpty();
    }
}

