using FluentValidation;
using ITHelpDesk.ServiceDesk.Api.Dtos;

namespace ITHelpDesk.ServiceDesk.Api.Validators;

public class CreateConfigurationItemRequestValidator : AbstractValidator<CreateConfigurationItemRequest>
{
    public CreateConfigurationItemRequestValidator()
    {
        RuleFor(r => r.CiKey).NotEmpty().MaximumLength(100);
        RuleFor(r => r.Name).NotEmpty().MaximumLength(200);
        RuleFor(r => r.CiType).NotEmpty().MaximumLength(100);
        RuleFor(r => r.Status).NotEmpty().MaximumLength(50);
        RuleFor(r => r.Environment).MaximumLength(50);
        RuleFor(r => r.Description).MaximumLength(4000);
    }
}

public class UpdateConfigurationItemRequestValidator : AbstractValidator<UpdateConfigurationItemRequest>
{
    public UpdateConfigurationItemRequestValidator()
    {
        Include(new CreateConfigurationItemRequestValidator());
    }
}

public class LinkTicketRequestValidator : AbstractValidator<LinkTicketRequest>
{
    public LinkTicketRequestValidator()
    {
        RuleFor(r => r.TicketId).GreaterThan(0);
        RuleFor(r => r.LinkedByUserId).GreaterThan(0);
        RuleFor(r => r.RelationshipType).MaximumLength(50);
    }
}

