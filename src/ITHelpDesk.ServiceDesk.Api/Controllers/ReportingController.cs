using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.ServiceDesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportingController : ControllerBase
{
    private readonly IReportingService _reportingService;

    public ReportingController(IReportingService reportingService)
    {
        _reportingService = reportingService;
    }

    [HttpGet("overview")]
    [ProducesResponseType(typeof(DashboardOverviewDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken cancellationToken)
    {
        var model = await _reportingService.GetTicketOverviewAsync(fromUtc, toUtc, cancellationToken);

        var dto = new DashboardOverviewDto
        {
            TotalTickets = model.TotalTickets,
            OpenTickets = model.OpenTickets,
            TicketsCreatedLast24h = model.TicketsCreatedLast24h,
            TicketsResolvedLast24h = model.TicketsResolvedLast24h,
            AverageResolutionHours = model.AverageResolutionHours,
            TicketsByStatus = new Dictionary<string, int>(model.TicketsByStatus)
        };

        return Ok(dto);
    }

    [HttpGet("sla")]
    [ProducesResponseType(typeof(SlaSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSlaSummary([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken cancellationToken)
    {
        var model = await _reportingService.GetSlaSummaryAsync(fromUtc, toUtc, cancellationToken);

        var dto = new SlaSummaryDto
        {
            ActiveSlas = model.ActiveSlas,
            BreachesLast24h = model.BreachesLast24h,
            BreachesLast7d = model.BreachesLast7d,
            AverageResponseMinutes = model.AverageResponseMinutes,
            AverageResolutionMinutes = model.AverageResolutionMinutes
        };

        return Ok(dto);
    }

    [HttpGet("agent-health")]
    [ProducesResponseType(typeof(AgentHealthSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAgentHealth([FromQuery] int lookbackMinutes = 60, CancellationToken cancellationToken = default)
    {
        var model = await _reportingService.GetAgentHealthAsync(lookbackMinutes, cancellationToken);

        var dto = new AgentHealthSummaryDto
        {
            KnownAgents = model.KnownAgents,
            OnlineAgents = model.OnlineAgents,
            OfflineAgents = model.OfflineAgents,
            PendingCommands = model.PendingCommands,
            InProgressCommands = model.InProgressCommands,
            FailedCommands = model.FailedCommands,
            LogsLast24h = model.LogsLast24h
        };

        return Ok(dto);
    }
}

