using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ITHelpDesk.AgentTelemetry.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Models;
using ITHelpDesk.ServiceDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.AgentTelemetry.Api.Controllers;

[ApiController]
[Route("api/telemetry")]
public class TelemetryController : ControllerBase
{
    private readonly IAgentTelemetryService _telemetryService;
    private readonly ILogger<TelemetryController> _logger;

    public TelemetryController(IAgentTelemetryService telemetryService, ILogger<TelemetryController> logger)
    {
        _telemetryService = telemetryService;
        _logger = logger;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(AgentRegistrationResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Register([FromBody] AgentRegistrationRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var registration = new AgentRegistrationModel
        {
            Hostname = request.Hostname,
            AgentVersion = request.AgentVersion,
            ExternalId = request.ExternalId,
            MachineName = request.MachineName,
            OperatingSystem = request.OperatingSystem,
            OsVersion = request.OsVersion,
            Environment = request.Environment,
            OperatingUser = request.OperatingUser,
            IpAddress = request.IpAddress,
            MacAddress = request.MacAddress,
            PolicyVersion = request.PolicyVersion
        };

        var result = await _telemetryService.RegisterAgentAsync(registration, cancellationToken);
        var response = new AgentRegistrationResponse
        {
            KartId = result.KartId,
            Policy = result.Policy is null ? null : new AgentPolicyResponse
            {
                AgentPolicyId = result.Policy.AgentPolicyId,
                Name = result.Policy.Name,
                Description = result.Policy.Description,
                HeartbeatIntervalSeconds = result.Policy.HeartbeatIntervalSeconds,
                PerformanceIntervalSeconds = result.Policy.PerformanceIntervalSeconds,
                InventoryIntervalMinutes = result.Policy.InventoryIntervalMinutes,
                ConfigurationJson = result.Policy.ConfigurationJson
            }
        };

        return Ok(response);
    }

    [HttpPost("inventory")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> IngestInventory([FromBody] InventoryIngestRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            await _telemetryService.IngestInventoryAsync(request.Payload, cancellationToken);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid inventory payload", detail: ex.Message);
        }
        return Accepted();
    }

    [HttpPost("heartbeat")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RecordHeartbeat([FromBody] HeartbeatRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var model = new HeartbeatEventModel(request.KartId, request.TimestampUtc == default ? DateTime.UtcNow : request.TimestampUtc);
        try
        {
            await _telemetryService.RecordHeartbeatAsync(model, cancellationToken);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid heartbeat", detail: ex.Message);
        }
        return Accepted();
    }

    [HttpPost("performance")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RecordPerformance([FromBody] PerfSampleRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var model = new PerfSampleModel
        {
            KartId = request.KartId,
            TimestampUtc = request.TimestampUtc == default ? DateTime.UtcNow : request.TimestampUtc,
            CpuPercent = request.CpuPercent,
            RamPercent = request.RamPercent,
            AdditionalMetrics = request.Metrics ?? new Dictionary<string, decimal>()
        };

        try
        {
            await _telemetryService.RecordPerformanceAsync(model, cancellationToken);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid performance sample", detail: ex.Message);
        }
        return Accepted();
    }

    [HttpPost("performance/batch")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RecordPerformanceBatch([FromBody] PerfBatchRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var samples = request.Samples.Select(s => new PerfSampleModel
        {
            KartId = s.KartId,
            TimestampUtc = s.TimestampUtc == default ? DateTime.UtcNow : s.TimestampUtc,
            CpuPercent = s.CpuPercent,
            RamPercent = s.RamPercent,
            AdditionalMetrics = s.Metrics ?? new Dictionary<string, decimal>()
        }).ToList();

        try
        {
            await _telemetryService.RecordPerformanceBatchAsync(samples, cancellationToken);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid performance batch", detail: ex.Message);
        }

        return Accepted();
    }

    [HttpPost("logs")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RecordLogs([FromBody] AgentLogBatchRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var models = request.Logs.Select(r => new AgentLogModel
        {
            KartId = r.KartId,
            Level = r.Level,
            Message = r.Message,
            TimestampUtc = r.TimestampUtc == default ? DateTime.UtcNow : r.TimestampUtc,
            Machine = r.Machine,
            Source = r.Source,
            Process = r.Process,
            ThreadId = r.ThreadId,
            Exception = r.Exception,
            Properties = r.Properties
        }).ToList();

        try
        {
            await _telemetryService.RecordAgentLogsAsync(models, cancellationToken);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid log payload", detail: ex.Message);
        }
        return Accepted();
    }

    [HttpGet("policy/{kartId:long}")]
    [ProducesResponseType(typeof(AgentPolicyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPolicy(long kartId, CancellationToken cancellationToken)
    {
        var policy = await _telemetryService.GetPolicyAsync(kartId, cancellationToken);
        if (policy is null)
        {
            return NotFound();
        }

        var dto = new AgentPolicyResponse
        {
            AgentPolicyId = policy.AgentPolicyId,
            Name = policy.Name,
            Description = policy.Description,
            HeartbeatIntervalSeconds = policy.HeartbeatIntervalSeconds,
            PerformanceIntervalSeconds = policy.PerformanceIntervalSeconds,
            InventoryIntervalMinutes = policy.InventoryIntervalMinutes,
            ConfigurationJson = policy.ConfigurationJson
        };

        return Ok(dto);
    }
}

