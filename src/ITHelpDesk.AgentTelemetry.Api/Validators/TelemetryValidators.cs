using FluentValidation;
using ITHelpDesk.AgentTelemetry.Api.Dtos;

namespace ITHelpDesk.AgentTelemetry.Api.Validators;

public class InventoryIngestRequestValidator : AbstractValidator<InventoryIngestRequest>
{
    public InventoryIngestRequestValidator()
    {
        RuleFor(r => r.Payload).NotEmpty();
    }
}

public class HeartbeatRequestValidator : AbstractValidator<HeartbeatRequest>
{
    public HeartbeatRequestValidator()
    {
        RuleFor(r => r.KartId).GreaterThan(0);
    }
}

public class PerfSampleRequestValidator : AbstractValidator<PerfSampleRequest>
{
    public PerfSampleRequestValidator()
    {
        RuleFor(r => r.KartId).GreaterThan(0);
        RuleFor(r => r.CpuPercent).InclusiveBetween(0, 100);
        RuleFor(r => r.RamPercent).InclusiveBetween(0, 100);
        RuleForEach(r => r.Metrics).ChildRules(dict =>
        {
            dict.RuleFor(x => x.Key).NotEmpty().MaximumLength(100);
            dict.RuleFor(x => x.Value).GreaterThanOrEqualTo(0);
        });
    }
}

public class AgentLogRequestValidator : AbstractValidator<AgentLogRequest>
{
    public AgentLogRequestValidator()
    {
        RuleFor(r => r.KartId).GreaterThan(0);
        RuleFor(r => r.Level).NotEmpty().MaximumLength(50);
        RuleFor(r => r.Machine).MaximumLength(200);
        RuleFor(r => r.Source).MaximumLength(200);
        RuleFor(r => r.Process).MaximumLength(200);
    }
}

public class AgentLogBatchRequestValidator : AbstractValidator<AgentLogBatchRequest>
{
    public AgentLogBatchRequestValidator()
    {
        RuleFor(r => r.Logs).NotEmpty();
        RuleForEach(r => r.Logs).SetValidator(new AgentLogRequestValidator());
    }
}

public class PerfBatchRequestValidator : AbstractValidator<PerfBatchRequest>
{
    public PerfBatchRequestValidator()
    {
        RuleFor(r => r.Samples).NotEmpty();
        RuleForEach(r => r.Samples).SetValidator(new PerfSampleRequestValidator());
    }
}

public class AgentRegistrationRequestValidator : AbstractValidator<AgentRegistrationRequest>
{
    public AgentRegistrationRequestValidator()
    {
        RuleFor(r => r.Hostname).NotEmpty().MaximumLength(200);
        RuleFor(r => r.AgentVersion).NotEmpty().MaximumLength(100);
        RuleFor(r => r.MachineName).MaximumLength(200);
        RuleFor(r => r.OperatingSystem).MaximumLength(200);
        RuleFor(r => r.OsVersion).MaximumLength(100);
        RuleFor(r => r.Environment).MaximumLength(100);
        RuleFor(r => r.ExternalId).MaximumLength(100);
        RuleFor(r => r.OperatingUser).MaximumLength(200);
        RuleFor(r => r.IpAddress).MaximumLength(100);
        RuleFor(r => r.MacAddress).MaximumLength(100);
        RuleFor(r => r.PolicyVersion).MaximumLength(50);
    }
}

