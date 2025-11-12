using FluentValidation;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Entities;

namespace ITHelpDesk.ServiceDesk.Api.Validators;

public class TicketTransitionRequestValidator : AbstractValidator<TicketTransitionRequest>
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        TicketStatus.New,
        TicketStatus.InProgress,
        TicketStatus.PendingApproval,
        TicketStatus.Resolved,
        TicketStatus.Closed,
        TicketStatus.Cancelled,
        TicketStatus.Reopened
    };

    public TicketTransitionRequestValidator()
    {
        RuleFor(r => r.UserId).GreaterThan(0);
        RuleFor(r => r.TargetStatus)
            .NotEmpty()
            .Must(status => ValidStatuses.Contains(status))
            .WithMessage("Invalid target status.");
        RuleFor(r => r.Reason).MaximumLength(500);
        RuleFor(r => r.Comment).MaximumLength(1000);
    }
}

