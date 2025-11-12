using ITHelpDesk.AgentTelemetry.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.AgentTelemetry.Api.Controllers;

[ApiController]
[Route("api/telemetry/commands")]
public class AgentCommandsController : ControllerBase
{
    private readonly IAgentCommandService _commandService;

    public AgentCommandsController(IAgentCommandService commandService)
    {
        _commandService = commandService;
    }

    [HttpPost("lease")]
    [ProducesResponseType(typeof(IEnumerable<CommandLeaseItem>), StatusCodes.Status200OK)]
    public async Task<IActionResult> LeaseCommands([FromBody] CommandLeaseRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var commands = await _commandService.LeasePendingCommandsAsync(request.KartId, request.MaxCommands, cancellationToken);
        var response = commands.Select(c => new CommandLeaseItem
        {
            AgentCommandId = c.AgentCommandId,
            CommandType = c.CommandType,
            Payload = c.Payload,
            LeaseToken = c.LeaseToken
        }).ToList();

        return Ok(response);
    }

    [HttpPost("complete")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Complete([FromBody] CommandResultRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(request.FailureReason))
            {
                await _commandService.FailCommandAsync(request.AgentCommandId, request.LeaseToken, request.FailureReason, cancellationToken);
            }
            else
            {
                await _commandService.CompleteCommandAsync(request.AgentCommandId, request.LeaseToken, request.ResultJson, cancellationToken);
            }

            return Accepted();
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to finalize command", detail: ex.Message);
        }
    }
}

