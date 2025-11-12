using System;
using System.Collections.Generic;
using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.ServiceDesk.Api.Controllers;

[ApiController]
[Route("api/agent-commands")]
public class AgentCommandsController : ControllerBase
{
    private readonly IAgentCommandService _commandService;
    private readonly IMapper _mapper;

    public AgentCommandsController(IAgentCommandService commandService, IMapper mapper)
    {
        _commandService = commandService;
        _mapper = mapper;
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(AgentCommandSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var summary = await _commandService.GetQueueSummaryAsync(cancellationToken);
        return Ok(_mapper.Map<AgentCommandSummaryDto>(summary));
    }

    [HttpPost]
    [ProducesResponseType(typeof(AgentCommandDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateAgentCommandRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var command = _mapper.Map<ITHelpDesk.ServiceDesk.Core.Entities.AgentCommand>(request);
        var created = await _commandService.QueueCommandAsync(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { commandId = created.AgentCommandId }, _mapper.Map<AgentCommandDto>(created));
    }

    [HttpGet("{commandId:long}")]
    [ProducesResponseType(typeof(AgentCommandDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long commandId, CancellationToken cancellationToken)
    {
        var command = await _commandService.GetCommandAsync(commandId, cancellationToken);
        if (command is null)
        {
            return NotFound();
        }

        return Ok(_mapper.Map<AgentCommandDto>(command));
    }

    [HttpGet("kart/{kartId:long}")]
    [ProducesResponseType(typeof(IEnumerable<AgentCommandDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetForKart(long kartId, CancellationToken cancellationToken)
    {
        var commands = await _commandService.GetCommandsAsync(kartId, cancellationToken);
        return Ok(_mapper.Map<IEnumerable<AgentCommandDto>>(commands));
    }

    [HttpPost("{commandId:long}/cancel")]
    [ProducesResponseType(typeof(AgentCommandDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(long commandId, CancellationToken cancellationToken)
    {
        try
        {
            var command = await _commandService.CancelCommandAsync(commandId, cancellationToken);
            return Ok(_mapper.Map<AgentCommandDto>(command));
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("bulunamadı", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound();
            }

            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to cancel command", detail: ex.Message);
        }
    }

    [HttpPost("{commandId:long}/retry")]
    [ProducesResponseType(typeof(AgentCommandDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Retry(long commandId, CancellationToken cancellationToken)
    {
        try
        {
            var command = await _commandService.RetryCommandAsync(commandId, cancellationToken);
            return Ok(_mapper.Map<AgentCommandDto>(command));
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("bulunamadı", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound();
            }

            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to retry command", detail: ex.Message);
        }
    }

    [HttpPost("retry-failed")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> RetryFailed([FromBody] RetryFailedCommandsRequest? request, CancellationToken cancellationToken)
    {
        var retried = await _commandService.RetryFailedCommandsAsync(request?.MaxRetries ?? 0, cancellationToken);
        return Ok(new { retried });
    }

    [HttpPost("release-stale")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReleaseStale([FromQuery] int thresholdMinutes = 15, CancellationToken cancellationToken = default)
    {
        if (thresholdMinutes <= 0)
        {
            thresholdMinutes = 15;
        }

        var released = await _commandService.ReleaseStaleCommandsAsync(TimeSpan.FromMinutes(thresholdMinutes), cancellationToken);
        return Ok(new { released });
    }
}

