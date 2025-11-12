using FluentValidation;
using ITHelpDesk.ServiceDesk.Api.Dtos;

namespace ITHelpDesk.ServiceDesk.Api.Validators;

public class CreateSlaRequestValidator : AbstractValidator<CreateSlaRequest>
{
    public CreateSlaRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(150);
        RuleFor(r => r.Description).MaximumLength(400);
        RuleFor(r => r.Priority).MaximumLength(20);
        RuleFor(r => r.TargetResponseMin).GreaterThan(0).When(r => r.TargetResponseMin.HasValue);
        RuleFor(r => r.TargetResolutionMin).GreaterThan(0).When(r => r.TargetResolutionMin.HasValue);
        RuleFor(r => r.CreatedByUserId).GreaterThan(0).When(r => r.CreatedByUserId.HasValue);
    }
}

public class UpdateSlaRequestValidator : AbstractValidator<UpdateSlaRequest>
{
    public UpdateSlaRequestValidator()
    {
        Include(new CreateSlaRequestValidator());
        RuleFor(r => r.UpdatedByUserId).GreaterThan(0);
    }
}

public class SlaApprovalActionRequestValidator : AbstractValidator<SlaApprovalActionRequest>
{
    public SlaApprovalActionRequestValidator()
    {
        RuleFor(r => r.UserId).GreaterThan(0);
        RuleFor(r => r.Notes).MaximumLength(1000);
    }
}

public class CreateCalendarRequestValidator : AbstractValidator<CreateCalendarRequest>
{
    public CreateCalendarRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(150);
        RuleFor(r => r.TimeZoneId).NotEmpty().MaximumLength(100);
        RuleForEach(r => r.Holidays).SetValidator(new CreateHolidayRequestValidator());
    }
}

public class CreateHolidayRequestValidator : AbstractValidator<CreateHolidayRequest>
{
    public CreateHolidayRequestValidator()
    {
        RuleFor(h => h.Name).NotEmpty().MaximumLength(150);
        RuleFor(h => h.HolidayDate).NotEmpty();
        RuleFor(h => h.StartTimeMinutes)
            .InclusiveBetween(0, 24 * 60)
            .When(h => !h.IsFullDay && h.StartTimeMinutes.HasValue);
        RuleFor(h => h.DurationMinutes)
            .GreaterThan(0)
            .When(h => !h.IsFullDay && h.DurationMinutes.HasValue);
    }
}

